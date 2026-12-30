using System.Formats.Asn1;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace InfrastructureExplorer.Infrastructure;

public sealed record LdapConnectionSettings(
    string Host,
    int Port,
    string SecurityMode,
    string? TrustedCaPem,
    int ConnectTimeoutSeconds,
    int SearchTimeoutSeconds);

public sealed record LdapEntryDto(
    string Dn,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Attributes)
{
    public string? GetFirst(string attributeName) =>
        Attributes.TryGetValue(attributeName, out var vals) && vals.Count > 0 ? vals[0] : null;

    public IReadOnlyList<string> GetAll(string attributeName) =>
        Attributes.TryGetValue(attributeName, out var vals) ? vals : [];
}

public sealed record LdapOperationResult(bool Success, int ResultCode, string Message);

internal enum LdapSearchScope
{
    BaseObject = 0,
    SingleLevel = 1,
    WholeSubtree = 2,
}

internal enum LdapDerefAliases
{
    NeverDerefAliases = 0,
}

/// <summary>
/// Zero-dependency, standards-compliant RFC 4511 LDAPv3 client built on .NET 10 TcpClient,
/// SslStream, and System.Formats.Asn1. Enforces strict TLS certificate validation for LDAPS
/// and StartTLS (with optional custom Root CA PEM) and never bypasses certificate verification.
/// </summary>
public sealed class LdapProtocolClient : IAsyncDisposable
{
    private const string StartTlsOid = "1.3.6.1.4.1.1466.20037";
    private TcpClient? _tcp;
    private Stream? _stream;
    private int _nextMessageId = 1;

    /// <summary>
    /// RFC 4515 LDAP filter escaping to prevent LDAP filter injection.
    /// </summary>
    public static string EscapeFilterValue(string input)
    {
        var sb = new StringBuilder(input.Length + 8);
        foreach (var ch in input)
        {
            switch (ch)
            {
                case '\\': sb.Append("\\5c"); break;
                case '*': sb.Append("\\2a"); break;
                case '(': sb.Append("\\28"); break;
                case ')': sb.Append("\\29"); break;
                case '\0': sb.Append("\\00"); break;
                default: sb.Append(ch); break;
            }
        }
        return sb.ToString();
    }

    public async Task ConnectAsync(LdapConnectionSettings settings, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            throw new InvalidOperationException("LDAP server hostname is required.");
        }

        _tcp = new TcpClient();
        using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        connectCts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(settings.ConnectTimeoutSeconds, 1, 60)));

        await _tcp.ConnectAsync(settings.Host.Trim(), settings.Port, connectCts.Token);
        _stream = _tcp.GetStream();

        if (string.Equals(settings.SecurityMode, "LDAPS", StringComparison.OrdinalIgnoreCase))
        {
            await UpgradeToTlsAsync(settings, connectCts.Token);
        }
        else if (string.Equals(settings.SecurityMode, "StartTLS", StringComparison.OrdinalIgnoreCase))
        {
            var startTlsRes = await SendStartTlsAsync(connectCts.Token);
            if (!startTlsRes.Success)
            {
                throw new AuthenticationException($"LDAP StartTLS failed (code {startTlsRes.ResultCode}): {startTlsRes.Message}");
            }
            await UpgradeToTlsAsync(settings, connectCts.Token);
        }
    }

    public async Task<LdapOperationResult> BindAsync(string bindDn, string password, int timeoutSeconds = 10, CancellationToken ct = default)
    {
        if (_stream is null)
        {
            throw new InvalidOperationException("LDAP client is not connected.");
        }

        var messageId = _nextMessageId++;
        var writer = new AsnWriter(AsnEncodingRules.BER);
        using (writer.PushSequence())
        {
            writer.WriteInteger(messageId);
            // BindRequest ::= [APPLICATION 0] SEQUENCE
            using (writer.PushSequence(new Asn1Tag(TagClass.Application, 0, true)))
            {
                writer.WriteInteger(3); // LDAPv3
                writer.WriteOctetString(Encoding.UTF8.GetBytes(bindDn ?? string.Empty));
                // simple [0] OCTET STRING
                writer.WriteOctetString(Encoding.UTF8.GetBytes(password ?? string.Empty), new Asn1Tag(TagClass.ContextSpecific, 0, false));
            }
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(timeoutSeconds, 1, 60)));

        var payload = writer.Encode();
        await _stream.WriteAsync(payload, cts.Token);
        await _stream.FlushAsync(cts.Token);

        var response = await ReadMessageAsync(cts.Token);
        return ParseLdapResult(response, expectedAppTag: 1);
    }

    public async Task<(LdapOperationResult Result, IReadOnlyList<LdapEntryDto> Entries)> SearchAsync(
        string baseDn,
        string filter,
        IReadOnlyList<string> attributes,
        int sizeLimit = 100,
        int timeoutSeconds = 10,
        CancellationToken ct = default)
    {
        if (_stream is null)
        {
            throw new InvalidOperationException("LDAP client is not connected.");
        }

        var messageId = _nextMessageId++;
        var writer = new AsnWriter(AsnEncodingRules.BER);
        using (writer.PushSequence())
        {
            writer.WriteInteger(messageId);
            // SearchRequest ::= [APPLICATION 3] SEQUENCE
            using (writer.PushSequence(new Asn1Tag(TagClass.Application, 3, true)))
            {
                writer.WriteOctetString(Encoding.UTF8.GetBytes(baseDn ?? string.Empty));
                writer.WriteEnumeratedValue(LdapSearchScope.WholeSubtree);
                writer.WriteEnumeratedValue(LdapDerefAliases.NeverDerefAliases);
                writer.WriteInteger(Math.Clamp(sizeLimit, 1, 1000));
                writer.WriteInteger(Math.Clamp(timeoutSeconds, 1, 120));
                writer.WriteBoolean(false); // typesOnly
                WriteFilter(writer, string.IsNullOrWhiteSpace(filter) ? "(objectClass=*)" : filter.Trim());
                using (writer.PushSequence())
                {
                    foreach (var attr in attributes.Where(a => !string.IsNullOrWhiteSpace(a)))
                    {
                        writer.WriteOctetString(Encoding.UTF8.GetBytes(attr.Trim()));
                    }
                }
            }
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(timeoutSeconds, 1, 120)));

        var payload = writer.Encode();
        await _stream.WriteAsync(payload, cts.Token);
        await _stream.FlushAsync(cts.Token);

        var entries = new List<LdapEntryDto>();
        while (true)
        {
            var msgBytes = await ReadMessageAsync(cts.Token);
            var reader = new AsnReader(msgBytes, AsnEncodingRules.BER);
            var seq = reader.ReadSequence();
            _ = seq.ReadInteger();
            var tag = seq.PeekTag();

            if (tag.TagClass == TagClass.Application && tag.TagValue == 4)
            {
                // SearchResultEntry ::= [APPLICATION 4] SEQUENCE
                entries.Add(ReadSearchEntry(seq));
            }
            else if (tag.TagClass == TagClass.Application && tag.TagValue == 19)
            {
                // SearchResultReference ::= [APPLICATION 19] SEQUENCE OF LDAPURL (skip)
                seq.ReadEncodedValue();
            }
            else if (tag.TagClass == TagClass.Application && tag.TagValue == 5)
            {
                // SearchResultDone ::= [APPLICATION 5] LDAPResult
                var done = ReadLdapResultBody(seq, new Asn1Tag(TagClass.Application, 5, true));
                return (done, entries);
            }
            else
            {
                return (new LdapOperationResult(false, 2, $"Unexpected LDAP response tag {tag.TagValue}."), entries);
            }
        }
    }

    private async Task<LdapOperationResult> SendStartTlsAsync(CancellationToken ct)
    {
        var messageId = _nextMessageId++;
        var writer = new AsnWriter(AsnEncodingRules.BER);
        using (writer.PushSequence())
        {
            writer.WriteInteger(messageId);
            // ExtendedRequest ::= [APPLICATION 23] SEQUENCE
            using (writer.PushSequence(new Asn1Tag(TagClass.Application, 23, true)))
            {
                writer.WriteOctetString(Encoding.ASCII.GetBytes(StartTlsOid), new Asn1Tag(TagClass.ContextSpecific, 0, false));
            }
        }

        var payload = writer.Encode();
        await _stream!.WriteAsync(payload, ct);
        await _stream.FlushAsync(ct);

        var response = await ReadMessageAsync(ct);
        return ParseLdapResult(response, expectedAppTag: 24);
    }

    private async Task UpgradeToTlsAsync(LdapConnectionSettings settings, CancellationToken ct)
    {
        X509Certificate2Collection? customRoots = null;
        if (!string.IsNullOrWhiteSpace(settings.TrustedCaPem))
        {
            customRoots = new X509Certificate2Collection();
            customRoots.ImportFromPem(settings.TrustedCaPem);
        }

        var ssl = new SslStream(
            _stream!,
            leaveInnerStreamOpen: false,
            userCertificateValidationCallback: (_, cert, chain, sslErrors) =>
            {
                if (sslErrors == SslPolicyErrors.None)
                {
                    return true;
                }

                if (customRoots is null || customRoots.Count == 0 || cert is null)
                {
                    return false;
                }

                using var customChain = new X509Chain();
                customChain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                customChain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
                customChain.ChainPolicy.CustomTrustStore.AddRange(customRoots);
                using var cert2 = new X509Certificate2(cert);
                var chainValid = customChain.Build(cert2);
                if (!chainValid)
                {
                    return false;
                }

                // Only allow RemoteCertificateChainErrors to be satisfied by CustomRootTrust; hostname mismatch still fails!
                return (sslErrors & ~SslPolicyErrors.RemoteCertificateChainErrors) == SslPolicyErrors.None;
            });

        await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
        {
            TargetHost = settings.Host.Trim(),
            EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
            CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
        }, ct);

        _stream = ssl;
    }

    private async Task<byte[]> ReadMessageAsync(CancellationToken ct)
    {
        var header = new List<byte>(16);
        var b0 = await ReadExactAsync(1, ct);
        header.Add(b0[0]);
        var b1 = await ReadExactAsync(1, ct);
        header.Add(b1[0]);

        int contentLength;
        if ((b1[0] & 0x80) == 0)
        {
            contentLength = b1[0];
        }
        else
        {
            var lenBytesCount = b1[0] & 0x7F;
            if (lenBytesCount is < 1 or > 4)
            {
                throw new InvalidDataException("Invalid BER length encoding in LDAP response.");
            }
            var lenBytes = await ReadExactAsync(lenBytesCount, ct);
            header.AddRange(lenBytes);
            contentLength = 0;
            foreach (var lb in lenBytes)
            {
                contentLength = (contentLength << 8) | lb;
            }
        }

        if (contentLength > 10 * 1024 * 1024)
        {
            throw new InvalidDataException("LDAP response exceeded maximum allowed message size.");
        }

        var body = await ReadExactAsync(contentLength, ct);
        var full = new byte[header.Count + body.Length];
        header.CopyTo(full, 0);
        Buffer.BlockCopy(body, 0, full, header.Count, body.Length);
        return full;
    }

    private async Task<byte[]> ReadExactAsync(int count, CancellationToken ct)
    {
        var buffer = new byte[count];
        var offset = 0;
        while (offset < count)
        {
            var read = await _stream!.ReadAsync(buffer.AsMemory(offset, count - offset), ct);
            if (read == 0)
            {
                throw new EndOfStreamException("LDAP server closed the connection unexpectedly.");
            }
            offset += read;
        }
        return buffer;
    }

    private static LdapOperationResult ParseLdapResult(byte[] messageBytes, int expectedAppTag)
    {
        var reader = new AsnReader(messageBytes, AsnEncodingRules.BER);
        var seq = reader.ReadSequence();
        _ = seq.ReadInteger();
        return ReadLdapResultBody(seq, new Asn1Tag(TagClass.Application, expectedAppTag, true));
    }

    private static LdapOperationResult ReadLdapResultBody(AsnReader seq, Asn1Tag appTag)
    {
        var body = seq.ReadSequence(appTag);
        var codeBytes = body.ReadEnumeratedBytes();
        var resultCode = codeBytes.Length > 0 ? codeBytes.Span[^1] : 0;
        _ = Encoding.UTF8.GetString(body.ReadOctetString()); // matchedDN
        var diagnostic = Encoding.UTF8.GetString(body.ReadOctetString());
        return new LdapOperationResult(resultCode == 0, resultCode, string.IsNullOrWhiteSpace(diagnostic) ? (resultCode == 0 ? "OK" : $"LDAP error code {resultCode}") : diagnostic);
    }

    private static LdapEntryDto ReadSearchEntry(AsnReader seq)
    {
        var entrySeq = seq.ReadSequence(new Asn1Tag(TagClass.Application, 4, true));
        var dn = Encoding.UTF8.GetString(entrySeq.ReadOctetString());
        var attrs = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        var attrList = entrySeq.ReadSequence();
        while (attrList.HasData)
        {
            var attrSeq = attrList.ReadSequence();
            var attrName = Encoding.UTF8.GetString(attrSeq.ReadOctetString());
            var valSet = attrSeq.ReadSetOf();
            var vals = new List<string>();
            while (valSet.HasData)
            {
                vals.Add(Encoding.UTF8.GetString(valSet.ReadOctetString()));
            }
            attrs[attrName] = vals;
        }
        return new LdapEntryDto(dn, attrs);
    }

    private static void WriteFilter(AsnWriter writer, string filter)
    {
        var f = filter.Trim();
        if (f.StartsWith('(') && f.EndsWith(')'))
        {
            f = f[1..^1].Trim();
        }

        if (f.StartsWith('&'))
        {
            using (writer.PushSetOf(new Asn1Tag(TagClass.ContextSpecific, 0, true)))
            {
                foreach (var child in SplitSubFilters(f[1..]))
                {
                    WriteFilter(writer, child);
                }
            }
            return;
        }

        if (f.StartsWith('|'))
        {
            using (writer.PushSetOf(new Asn1Tag(TagClass.ContextSpecific, 1, true)))
            {
                foreach (var child in SplitSubFilters(f[1..]))
                {
                    WriteFilter(writer, child);
                }
            }
            return;
        }

        if (f.StartsWith('!'))
        {
            var children = SplitSubFilters(f[1..]);
            using (writer.PushSequence(new Asn1Tag(TagClass.ContextSpecific, 2, true)))
            {
                if (children.Count > 0)
                {
                    WriteFilter(writer, children[0]);
                }
            }
            return;
        }

        var eqIdx = f.IndexOf('=');
        if (eqIdx <= 0)
        {
            // Fallback present filter on objectClass
            writer.WriteOctetString(Encoding.UTF8.GetBytes("objectClass"), new Asn1Tag(TagClass.ContextSpecific, 7, false));
            return;
        }

        var attr = f[..eqIdx].Trim();
        var val = f[(eqIdx + 1)..];
        if (val == "*")
        {
            // present [7] AttributeDescription
            writer.WriteOctetString(Encoding.UTF8.GetBytes(attr), new Asn1Tag(TagClass.ContextSpecific, 7, false));
            return;
        }

        if (val.Contains('*'))
        {
            // substrings [4] SEQUENCE { type AttributeDescription, substrings SEQUENCE OF CHOICE }
            using (writer.PushSequence(new Asn1Tag(TagClass.ContextSpecific, 4, true)))
            {
                writer.WriteOctetString(Encoding.UTF8.GetBytes(attr));
                using (writer.PushSequence())
                {
                    var parts = val.Split('*');
                    for (var i = 0; i < parts.Length; i++)
                    {
                        if (string.IsNullOrEmpty(parts[i])) continue;
                        var tagNum = i == 0 ? 0 : (i == parts.Length - 1 ? 2 : 1);
                        writer.WriteOctetString(UnescapeFilterBytes(parts[i]), new Asn1Tag(TagClass.ContextSpecific, tagNum, false));
                    }
                }
            }
            return;
        }

        // equalityMatch [3] AttributeValueAssertion
        using (writer.PushSequence(new Asn1Tag(TagClass.ContextSpecific, 3, true)))
        {
            writer.WriteOctetString(Encoding.UTF8.GetBytes(attr));
            writer.WriteOctetString(UnescapeFilterBytes(val));
        }
    }

    private static List<string> SplitSubFilters(string input)
    {
        var result = new List<string>();
        var depth = 0;
        var start = -1;
        for (var i = 0; i < input.Length; i++)
        {
            if (input[i] == '(')
            {
                if (depth == 0) start = i;
                depth++;
            }
            else if (input[i] == ')')
            {
                depth--;
                if (depth == 0 && start >= 0)
                {
                    result.Add(input[start..(i + 1)]);
                    start = -1;
                }
            }
        }
        return result;
    }

    private static byte[] UnescapeFilterBytes(string value)
    {
        var ms = new MemoryStream();
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '\\' && i + 2 < value.Length
                && byte.TryParse(value.AsSpan(i + 1, 2), System.Globalization.NumberStyles.HexNumber, null, out var b))
            {
                ms.WriteByte(b);
                i += 2;
            }
            else
            {
                var utf8 = Encoding.UTF8.GetBytes(value.AsSpan(i, 1).ToArray());
                ms.Write(utf8, 0, utf8.Length);
            }
        }
        return ms.ToArray();
    }

    public ValueTask DisposeAsync()
    {
        try
        {
            _stream?.Dispose();
        }
        catch
        {
            // ignore dispose errors
        }
        try
        {
            _tcp?.Dispose();
        }
        catch
        {
            // ignore dispose errors
        }
        return ValueTask.CompletedTask;
    }
}
