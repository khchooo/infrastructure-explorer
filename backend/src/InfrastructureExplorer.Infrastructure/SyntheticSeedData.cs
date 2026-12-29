using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureExplorer.Infrastructure;

/// <summary>
/// Deterministic 100% synthetic seed data for Bambuchabank and E2E-M1-01.
/// Stable UUIDs guarantee idempotent repeatable seeding without changing canonical IDs.
/// </summary>
public static class SyntheticSeedData
{
    // Workspaces
    public static readonly Guid WsCoreId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    public static readonly Guid WsPaymentsId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    public static readonly Guid WsSecurityId = Guid.Parse("11111111-1111-1111-1111-111111111103");

    // Object Types
    public static readonly Guid TypeSystemId = Guid.Parse("12000000-0000-0000-0000-000000000001");
    public static readonly Guid TypeApplicationId = Guid.Parse("12000000-0000-0000-0000-000000000002");
    public static readonly Guid TypeServiceId = Guid.Parse("12000000-0000-0000-0000-000000000003");
    public static readonly Guid TypeDatabaseId = Guid.Parse("12000000-0000-0000-0000-000000000004");
    public static readonly Guid TypeGatewayId = Guid.Parse("12000000-0000-0000-0000-000000000005");
    public static readonly Guid TypeQueueId = Guid.Parse("12000000-0000-0000-0000-000000000006");

    // Relationship Types
    public static readonly Guid RelTypeDependsOnId = Guid.Parse("13000000-0000-0000-0000-000000000001");
    public static readonly Guid RelTypeCallsApiId = Guid.Parse("13000000-0000-0000-0000-000000000002");
    public static readonly Guid RelTypeReadsWritesId = Guid.Parse("13000000-0000-0000-0000-000000000003");
    public static readonly Guid RelTypePublishesToId = Guid.Parse("13000000-0000-0000-0000-000000000004");
    public static readonly Guid RelTypeAuthenticatesViaId = Guid.Parse("13000000-0000-0000-0000-000000000005");

    // Canonical Objects (E2E-M1-01 + reuse/denial fixtures)
    public static readonly Guid ObjSysIdentityId = Guid.Parse("22222222-2222-2222-2222-222222222201");
    public static readonly Guid ObjSvcAuthTokenId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    public static readonly Guid ObjAppDigitalBankingId = Guid.Parse("22222222-2222-2222-2222-222222222203");
    public static readonly Guid ObjAppAiAgentId = Guid.Parse("22222222-2222-2222-2222-222222222204");
    public static readonly Guid ObjSvcAiOrchestratorId = Guid.Parse("22222222-2222-2222-2222-222222222205");
    public static readonly Guid ObjDbLedgerCoreId = Guid.Parse("22222222-2222-2222-2222-222222222206");
    public static readonly Guid ObjAppPaymentSwitchId = Guid.Parse("22222222-2222-2222-2222-222222222207");
    public static readonly Guid ObjSvcVaultHsmId = Guid.Parse("22222222-2222-2222-2222-222222222208");

    // Explicit Reuse Grants
    public static readonly Guid GrantAuthTokenToPaymentsId = Guid.Parse("33333333-3333-3333-3333-333333333301");

    // Relationships
    public static readonly Guid RelDigitalBankingAuthId = Guid.Parse("44444444-4444-4444-4444-444444444401");
    public static readonly Guid RelAiAgentAuthId = Guid.Parse("44444444-4444-4444-4444-444444444402");
    public static readonly Guid RelPaymentSwitchAuthId = Guid.Parse("44444444-4444-4444-4444-444444444403");
    public static readonly Guid RelDigitalBankingLedgerId = Guid.Parse("44444444-4444-4444-4444-444444444404");

    private static readonly DateTime SeedTimestamp = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    public static async Task SeedAsync(ExplorerDbContext db, CancellationToken ct = default)
    {
        await UpsertWorkspacesAsync(db, ct);
        await UpsertObjectTypesAsync(db, ct);
        await UpsertRelationshipTypesAsync(db, ct);
        await db.SaveChangesAsync(ct);

        await UpsertCatalogObjectsAsync(db, ct);
        await db.SaveChangesAsync(ct);

        await UpsertReuseGrantsAsync(db, ct);
        await UpsertRelationshipsAsync(db, ct);
        await db.SaveChangesAsync(ct);
    }

    private static async Task UpsertWorkspacesAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var workspaces = new[]
        {
            new Workspace
            {
                Id = WsCoreId,
                Key = "WS-BAMBUCHA-CORE",
                Name = "Bambuchabank Core Platform",
                Description = "Synthetic core digital banking, identity, and Enterprise AI Agent architecture workspace.",
                DefaultClassification = DataClassification.Internal,
                CreatedAtUtc = SeedTimestamp,
            },
            new Workspace
            {
                Id = WsPaymentsId,
                Key = "WS-BAMBUCHA-PAYMENTS",
                Name = "Bambuchabank Payments",
                Description = "Synthetic payment switching and clearing workspace demonstrating governed cross-workspace reuse.",
                DefaultClassification = DataClassification.Internal,
                CreatedAtUtc = SeedTimestamp,
            },
            new Workspace
            {
                Id = WsSecurityId,
                Key = "WS-BAMBUCHA-SECURITY",
                Name = "Bambuchabank Security Vault",
                Description = "Synthetic restricted cryptographic & HSM workspace with no automatic cross-workspace reuse.",
                DefaultClassification = DataClassification.HighlyRestricted,
                CreatedAtUtc = SeedTimestamp,
            },
        };

        var existing = await db.Workspaces.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var ws in workspaces)
        {
            if (!existing.Contains(ws.Id))
            {
                db.Workspaces.Add(ws);
            }
        }
    }

    private static async Task UpsertObjectTypesAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var types = new[]
        {
            new ObjectType { Id = TypeSystemId, Key = "System", Name = "System", Category = "access", AllowedParentTypeKeys = ["System"], SchemaVersion = 1, IsActive = true },
            new ObjectType { Id = TypeApplicationId, Key = "Application", Name = "Application", Category = "api", AllowedParentTypeKeys = ["System"], SchemaVersion = 1, IsActive = true },
            new ObjectType { Id = TypeServiceId, Key = "Service", Name = "Service", Category = "auth", AllowedParentTypeKeys = ["System", "Application", "Service"], SchemaVersion = 1, IsActive = true },
            new ObjectType { Id = TypeDatabaseId, Key = "Database", Name = "Database", Category = "data", AllowedParentTypeKeys = ["System", "Application"], SchemaVersion = 1, IsActive = true },
            new ObjectType { Id = TypeGatewayId, Key = "Gateway", Name = "API Gateway", Category = "access", AllowedParentTypeKeys = ["System", "Application"], SchemaVersion = 1, IsActive = true },
            new ObjectType { Id = TypeQueueId, Key = "Queue", Name = "Message Queue", Category = "events", AllowedParentTypeKeys = ["System", "Application"], SchemaVersion = 1, IsActive = true },
        };

        var existing = await db.ObjectTypes.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in types)
        {
            if (!existing.Contains(item.Id))
            {
                db.ObjectTypes.Add(item);
            }
        }
    }

    private static async Task UpsertRelationshipTypesAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var relTypes = new[]
        {
            new RelationshipType
            {
                Id = RelTypeDependsOnId,
                Key = "DEPENDS_ON",
                Name = "Depends On",
                AllowedSourceTypeKeys = ["System", "Application", "Service", "Gateway"],
                AllowedTargetTypeKeys = ["System", "Application", "Service", "Database", "Gateway", "Queue"],
                DefaultFlowCategory = "api",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypeCallsApiId,
                Key = "CALLS_API",
                Name = "Calls API",
                AllowedSourceTypeKeys = ["Application", "Service", "Gateway"],
                AllowedTargetTypeKeys = ["Application", "Service", "Gateway"],
                DefaultFlowCategory = "api",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypeReadsWritesId,
                Key = "READS_WRITES",
                Name = "Reads / Writes",
                AllowedSourceTypeKeys = ["Application", "Service"],
                AllowedTargetTypeKeys = ["Database"],
                DefaultFlowCategory = "data",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypePublishesToId,
                Key = "PUBLISHES_TO",
                Name = "Publishes Events To",
                AllowedSourceTypeKeys = ["Application", "Service"],
                AllowedTargetTypeKeys = ["Queue"],
                DefaultFlowCategory = "events",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypeAuthenticatesViaId,
                Key = "AUTHENTICATES_VIA",
                Name = "Authenticates Via",
                AllowedSourceTypeKeys = ["Application", "Service", "Gateway"],
                AllowedTargetTypeKeys = ["Service", "Gateway"],
                DefaultFlowCategory = "auth",
                IsDirected = true,
            },
        };

        var existing = await db.RelationshipTypes.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in relTypes)
        {
            if (!existing.Contains(item.Id))
            {
                db.RelationshipTypes.Add(item);
            }
        }
    }

    private static async Task UpsertCatalogObjectsAsync(ExplorerDbContext db, CancellationToken ct)
    {
        // Ordered parents-before-children for FK safety.
        var objects = new[]
        {
            new CatalogObject
            {
                Id = ObjSysIdentityId,
                ObjectKey = "SYS-IDENTITY-PLATFORM",
                ObjectTypeId = TypeSystemId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Bambucha Identity Platform",
                Description = "Synthetic identity and access system containing core token and federation services.",
                OwnerTeam = "Identity Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = null,
                SensitiveNotes = null,
                AttributesJson = "{\"tier\":\"Tier-1\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSvcAuthTokenId,
                ObjectKey = "SVC-AUTH-TOKEN",
                ObjectTypeId = TypeServiceId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjSysIdentityId,
                Title = "Identity Token Service",
                Description = "Reusable OIDC token issuance and introspection service from E2E-M1-01. Granted for reuse in Payments.",
                OwnerTeam = "Identity Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = "svc-auth-token.internal.bambuchabank.example:8443",
                SensitiveNotes = "Synthetic restricted note: mutual TLS issuer zone AUTH-Z1 (fictional example).",
                AttributesJson = "{\"protocol\":\"OIDC\",\"scenario\":\"E2E-M1-01\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjAppDigitalBankingId,
                ObjectKey = "APP-DIGITAL-BANKING",
                ObjectTypeId = TypeApplicationId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Bambucha Digital Banking",
                Description = "Synthetic retail & business digital banking channel application (E2E-M1-01 dependent #1).",
                OwnerTeam = "Digital Channels Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = "digital-banking.internal.bambuchabank.example",
                SensitiveNotes = "Synthetic restricted note: channel edge zone DMZ-SYNTH-01.",
                AttributesJson = "{\"channel\":\"Mobile/Web\",\"scenario\":\"E2E-M1-01\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjAppAiAgentId,
                ObjectKey = "APP-AI-AGENT",
                ObjectTypeId = TypeApplicationId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Enterprise AI Agent Gateway",
                Description = "Synthetic Enterprise AI Agent reference product entry application (E2E-M1-01 dependent #2).",
                OwnerTeam = "AI Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = "ai-agent-gw.internal.bambuchabank.example",
                SensitiveNotes = "Synthetic restricted note: guardrail egress policy AI-POL-01.",
                AttributesJson = "{\"referenceProduct\":\"Enterprise AI Agent\",\"scenario\":\"E2E-M1-01\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSvcAiOrchestratorId,
                ObjectKey = "SVC-AI-ORCHESTRATOR",
                ObjectTypeId = TypeServiceId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjAppAiAgentId,
                Title = "AI Agent Orchestrator Service",
                Description = "Direct internal service child of Enterprise AI Agent Gateway routing policy-checked tool calls.",
                OwnerTeam = "AI Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = null,
                SensitiveNotes = null,
                AttributesJson = "{\"referenceProduct\":\"Enterprise AI Agent\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjDbLedgerCoreId,
                ObjectKey = "DB-LEDGER-CORE",
                ObjectTypeId = TypeDatabaseId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Core Ledger PostgreSQL Cluster",
                Description = "Synthetic restricted core ledger database (visible only to Restricted+ clearance identities).",
                OwnerTeam = "Core Data Engineering",
                Environment = "Synthetic",
                Classification = DataClassification.Restricted,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = "pg-ledger-primary.internal.bambuchabank.example:5432",
                SensitiveNotes = "Synthetic restricted note: synchronous standby cluster LEDGER-DR-SYNTH.",
                AttributesJson = "{\"engine\":\"PostgreSQL 16\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjAppPaymentSwitchId,
                ObjectKey = "APP-PAYMENT-SWITCH",
                ObjectTypeId = TypeApplicationId,
                WorkspaceId = WsPaymentsId,
                ParentObjectId = null,
                Title = "Bambucha Payment Switch",
                Description = "Synthetic payment switch in Payments workspace reusing SVC-AUTH-TOKEN via explicit cross-workspace grant.",
                OwnerTeam = "Payments Engineering",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = null,
                SensitiveNotes = null,
                AttributesJson = "{\"domain\":\"Payments\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSvcVaultHsmId,
                ObjectKey = "SVC-VAULT-HSM",
                ObjectTypeId = TypeServiceId,
                WorkspaceId = WsSecurityId,
                ParentObjectId = null,
                Title = "Synthetic HSM Key Custodian",
                Description = "Highly restricted security service with NO cross-workspace reuse grants (demonstrates denied access).",
                OwnerTeam = "Cryptography & IAM",
                Environment = "Synthetic",
                Classification = DataClassification.HighlyRestricted,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = "hsm-custodian.vault.bambuchabank.example",
                SensitiveNotes = "Synthetic highly restricted note: quorum ceremony partition HSM-SYNTH-99.",
                AttributesJson = "{\"securityZone\":\"Vault\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
        };

        var existing = await db.CatalogObjects.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in objects)
        {
            if (!existing.Contains(item.Id))
            {
                db.CatalogObjects.Add(item);
            }
        }
    }

    private static async Task UpsertReuseGrantsAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var existing = await db.ObjectReuseGrants.Select(x => x.Id).ToHashSetAsync(ct);
        if (!existing.Contains(GrantAuthTokenToPaymentsId))
        {
            db.ObjectReuseGrants.Add(new ObjectReuseGrant
            {
                Id = GrantAuthTokenToPaymentsId,
                ObjectId = ObjSvcAuthTokenId,
                TargetWorkspaceId = WsPaymentsId,
                GrantedBy = "admin-sec",
                Reason = "Authorized cross-workspace reuse of Identity Token Service for Bambucha Payment Switch.",
                IsActive = true,
                CreatedAtUtc = SeedTimestamp,
                ExpiresAtUtc = null,
            });
        }
    }

    private static async Task UpsertRelationshipsAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var rels = new[]
        {
            new CatalogRelationship
            {
                Id = RelDigitalBankingAuthId,
                RelationshipKey = "REL-001",
                SourceObjectId = ObjAppDigitalBankingId,
                TargetObjectId = ObjSvcAuthTokenId,
                RelationshipTypeId = RelTypeDependsOnId,
                WorkspaceId = WsCoreId,
                Protocol = "OIDC-HTTPS",
                ChannelOrPort = "443",
                Purpose = "E2E-M1-01: Digital Banking token issuance & session verification.",
                Criticality = "High",
                Classification = DataClassification.Internal,
                SensitiveDetails = "Synthetic token audience aud=bambucha-digital-banking.",
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelAiAgentAuthId,
                RelationshipKey = "REL-002",
                SourceObjectId = ObjAppAiAgentId,
                TargetObjectId = ObjSvcAuthTokenId,
                RelationshipTypeId = RelTypeDependsOnId,
                WorkspaceId = WsCoreId,
                Protocol = "OIDC-HTTPS",
                ChannelOrPort = "443",
                Purpose = "E2E-M1-01: Enterprise AI Agent Gateway identity token validation.",
                Criticality = "High",
                Classification = DataClassification.Internal,
                SensitiveDetails = "Synthetic token audience aud=bambucha-ai-agent.",
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelPaymentSwitchAuthId,
                RelationshipKey = "REL-003",
                SourceObjectId = ObjAppPaymentSwitchId,
                TargetObjectId = ObjSvcAuthTokenId,
                RelationshipTypeId = RelTypeAuthenticatesViaId,
                WorkspaceId = WsPaymentsId,
                Protocol = "OIDC-mTLS",
                ChannelOrPort = "8443",
                Purpose = "Cross-workspace authentication via explicit reuse grant GRANT-001.",
                Criticality = "High",
                Classification = DataClassification.Internal,
                SensitiveDetails = null,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelDigitalBankingLedgerId,
                RelationshipKey = "REL-004",
                SourceObjectId = ObjAppDigitalBankingId,
                TargetObjectId = ObjDbLedgerCoreId,
                RelationshipTypeId = RelTypeReadsWritesId,
                WorkspaceId = WsCoreId,
                Protocol = "PostgreSQL-TLS",
                ChannelOrPort = "5432",
                Purpose = "Restricted ledger read/write relationship hidden from Internal-only viewers.",
                Criticality = "Critical",
                Classification = DataClassification.Restricted,
                SensitiveDetails = "Synthetic restricted connection pool LEDGER-RW-POOL.",
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
        };

        var existing = await db.CatalogRelationships.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in rels)
        {
            if (!existing.Contains(item.Id))
            {
                db.CatalogRelationships.Add(item);
            }
        }
    }
}
