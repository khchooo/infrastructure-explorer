import { type FormEvent, useCallback, useEffect, useState } from 'react';
import { ApiClientError, adminAuthApi } from '../api/client';
import type {
  AuthMethodSettingsDto,
  BuiltInRoleDto,
  LdapConfigDto,
  LdapGroupRoleMappingDto,
  LdapPreviewGroupDto,
  LdapPreviewUserDto,
  LdapSyncRunDto,
  LdapTestAuthResultDto,
  LdapTestConnectionResultDto,
  ManagedUserDto,
} from '../api/types';
import { useLocale } from '../i18n/locales';

export function AdminAuthUsersPanel({ user, mode }: { user: string; mode: 'users' | 'ldap' }) {
  const { messages } = useLocale();
  const ta = messages.authAdmin;

  const [roles, setRoles] = useState<BuiltInRoleDto[]>([]);
  const [users, setUsers] = useState<ManagedUserDto[]>([]);
  const [authSettings, setAuthSettings] = useState<AuthMethodSettingsDto | null>(null);
  const [ldapConfig, setLdapConfig] = useState<LdapConfigDto | null>(null);
  const [mappings, setMappings] = useState<LdapGroupRoleMappingDto[]>([]);
  const [syncHistory, setSyncHistory] = useState<LdapSyncRunDto[]>([]);
  const [denied, setDenied] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  // Create local user form
  const [newUsername, setNewUsername] = useState('');
  const [newDisplayName, setNewDisplayName] = useState('');
  const [newEmail, setNewEmail] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [newRole, setNewRole] = useState('Viewer');

  // LDAP editable state
  const [ldapEnabled, setLdapEnabled] = useState(false);
  const [ldapHost, setLdapHost] = useState('');
  const [ldapPort, setLdapPort] = useState(636);
  const [ldapSecMode, setLdapSecMode] = useState('LDAPS');
  const [ldapBaseDn, setLdapBaseDn] = useState('');
  const [ldapUserBase, setLdapUserBase] = useState('');
  const [ldapGroupBase, setLdapGroupBase] = useState('');
  const [ldapBindDn, setLdapBindDn] = useState('');
  const [ldapBindSecret, setLdapBindSecret] = useState('');
  const [ldapUserFilter, setLdapUserFilter] = useState('(&(objectClass=user)(sAMAccountName={username}))');
  const [ldapGroupFilter, setLdapGroupFilter] = useState('(objectClass=group)');
  const [ldapUsernameAttr, setLdapUsernameAttr] = useState('sAMAccountName');
  const [ldapDisplayAttr, setLdapDisplayAttr] = useState('displayName');
  const [ldapEmailAttr, setLdapEmailAttr] = useState('mail');
  const [ldapMemberAttr, setLdapMemberAttr] = useState('memberOf');
  const [ldapAllowedGroupsText, setLdapAllowedGroupsText] = useState('');
  const [ldapConnectTimeout, setLdapConnectTimeout] = useState(5);
  const [ldapSearchTimeout, setLdapSearchTimeout] = useState(10);
  const [ldapSyncInterval, setLdapSyncInterval] = useState(60);

  // LDAP test & preview state
  const [connResult, setConnResult] = useState<LdapTestConnectionResultDto | null>(null);
  const [testAuthUser, setTestAuthUser] = useState('');
  const [testAuthPass, setTestAuthPass] = useState('');
  const [authResult, setAuthResult] = useState<LdapTestAuthResultDto | null>(null);
  const [previewUsers, setPreviewUsers] = useState<LdapPreviewUserDto[] | null>(null);
  const [previewGroups, setPreviewGroups] = useState<LdapPreviewGroupDto[] | null>(null);

  // New AD group mapping form
  const [mapGroup, setMapGroup] = useState('');
  const [mapSystemRole, setMapSystemRole] = useState('InfrastructureArchitect');
  const [mapWorkspaceKey, setMapWorkspaceKey] = useState('*');
  const [mapWorkspaceRole, setMapWorkspaceRole] = useState('Editor');
  const [mapClearance, setMapClearance] = useState('Internal');

  const loadData = useCallback(async () => {
    if (!user) return;
    setError(null);
    setDenied(false);
    try {
      const roleRows = await adminAuthApi.listRoles(user);
      setRoles(roleRows);
    } catch {
      // ignore
    }

    try {
      if (mode === 'users') {
        const uRows = await adminAuthApi.listUsers(user);
        setUsers(uRows);
      } else {
        const [aSet, lCfg, mRows, sRows] = await Promise.all([
          adminAuthApi.getAuthSettings(user),
          adminAuthApi.getLdapConfig(user),
          adminAuthApi.listLdapRoleMappings(user),
          adminAuthApi.listLdapSyncHistory(user, 15),
        ]);
        setAuthSettings(aSet);
        setLdapConfig(lCfg);
        setMappings(mRows);
        setSyncHistory(sRows);

        setLdapEnabled(lCfg.enabled);
        setLdapHost(lCfg.host);
        setLdapPort(lCfg.port);
        setLdapSecMode(lCfg.securityMode);
        setLdapBaseDn(lCfg.baseDn);
        setLdapUserBase(lCfg.userSearchBase);
        setLdapGroupBase(lCfg.groupSearchBase);
        setLdapBindDn(lCfg.bindDn);
        setLdapBindSecret('');
        setLdapUserFilter(lCfg.userSearchFilter);
        setLdapGroupFilter(lCfg.groupSearchFilter);
        setLdapUsernameAttr(lCfg.usernameAttribute);
        setLdapDisplayAttr(lCfg.displayNameAttribute);
        setLdapEmailAttr(lCfg.emailAttribute);
        setLdapMemberAttr(lCfg.groupMembershipAttribute);
        setLdapAllowedGroupsText(lCfg.allowedGroups.join(', '));
        setLdapConnectTimeout(lCfg.connectTimeoutSeconds);
        setLdapSearchTimeout(lCfg.searchTimeoutSeconds);
        setLdapSyncInterval(lCfg.syncIntervalMinutes);
      }
    } catch (err) {
      if (err instanceof ApiClientError && err.status === 403) {
        setDenied(true);
      } else {
        setError((err as Error).message);
      }
    }
  }, [user, mode]);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const handleCreateUser = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      await adminAuthApi.createUser(user, {
        username: newUsername.trim(),
        displayName: newDisplayName.trim(),
        email: newEmail.trim(),
        password: newPassword,
        systemRole: newRole,
      });
      setNewUsername('');
      setNewDisplayName('');
      setNewEmail('');
      setNewPassword('');
      setNotice('Local user created.');
      await loadData();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleToggleUserActive = async (target: ManagedUserDto) => {
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      await adminAuthApi.updateUser(user, target.id, { isActive: !target.isActive });
      await loadData();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleChangeUserRole = async (target: ManagedUserDto, nextRole: string) => {
    setBusy(true);
    setError(null);
    try {
      await adminAuthApi.updateUser(user, target.id, { systemRole: nextRole });
      await loadData();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleSaveAuthSettings = async (e: FormEvent) => {
    e.preventDefault();
    if (!authSettings) return;
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      const updated = await adminAuthApi.updateAuthSettings(user, {
        localAccountsEnabled: authSettings.localAccountsEnabled,
        ldapEnabled: authSettings.ldapEnabled,
        oidcEnabled: authSettings.oidcEnabled,
        oidcAuthority: authSettings.oidcAuthority,
        oidcAudience: authSettings.oidcAudience,
        oidcRequireHttps: authSettings.oidcRequireHttps,
        sessionTtlHours: authSettings.sessionTtlHours,
      });
      setAuthSettings(updated);
      setNotice('Authentication method settings saved.');
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleSaveLdap = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      const allowedGroups = ldapAllowedGroupsText
        .split(',')
        .map((g) => g.trim())
        .filter(Boolean);
      const updated = await adminAuthApi.updateLdapConfig(user, {
        enabled: ldapEnabled,
        host: ldapHost,
        port: Number(ldapPort),
        securityMode: ldapSecMode,
        trustedCaPem: null,
        clearTrustedCaPem: false,
        baseDn: ldapBaseDn,
        userSearchBase: ldapUserBase,
        groupSearchBase: ldapGroupBase,
        bindDn: ldapBindDn,
        bindSecret: ldapBindSecret.trim() || null,
        clearBindSecret: false,
        userSearchFilter: ldapUserFilter,
        groupSearchFilter: ldapGroupFilter,
        usernameAttribute: ldapUsernameAttr,
        displayNameAttribute: ldapDisplayAttr,
        emailAttribute: ldapEmailAttr,
        groupMembershipAttribute: ldapMemberAttr,
        allowedGroups,
        connectTimeoutSeconds: Number(ldapConnectTimeout),
        searchTimeoutSeconds: Number(ldapSearchTimeout),
        syncIntervalMinutes: Number(ldapSyncInterval),
      });
      setLdapConfig(updated);
      setLdapBindSecret('');
      setNotice('LDAP configuration saved.');
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleTestConnection = async () => {
    setBusy(true);
    setError(null);
    try {
      setConnResult(await adminAuthApi.testLdapConnection(user));
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleTestAuth = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      setAuthResult(await adminAuthApi.testLdapAuth(user, testAuthUser, testAuthPass));
      setTestAuthPass('');
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handlePreviewUsers = async () => {
    setBusy(true);
    setError(null);
    try {
      setPreviewUsers(await adminAuthApi.previewLdapUsers(user, 25));
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handlePreviewGroups = async () => {
    setBusy(true);
    setError(null);
    try {
      setPreviewGroups(await adminAuthApi.previewLdapGroups(user, 50));
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleRunSync = async () => {
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      const run = await adminAuthApi.syncLdapUsers(user);
      setNotice(
        `LDAP sync ${run.status}: scanned=${run.usersScanned}, created=${run.usersCreated}, updated=${run.usersUpdated}, disabled=${run.usersDisabled}.`,
      );
      await loadData();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleAddMapping = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await adminAuthApi.upsertLdapRoleMapping(user, {
        groupIdentifier: mapGroup.trim(),
        systemRole: mapSystemRole,
        workspaceKey: mapWorkspaceKey.trim() || '*',
        workspaceRole: mapWorkspaceRole,
        clearance: mapClearance,
        canRevealSensitive: mapSystemRole === 'SystemAdministrator' || mapSystemRole === 'SecurityReviewer',
        canReadAudit: mapSystemRole === 'SystemAdministrator' || mapSystemRole === 'SecurityReviewer',
        canExportSensitive: mapSystemRole === 'SystemAdministrator',
      });
      setMapGroup('');
      await loadData();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleDeleteMapping = async (id: string) => {
    setBusy(true);
    try {
      await adminAuthApi.deleteLdapRoleMapping(user, id);
      await loadData();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  if (denied) {
    return (
      <section className="ash-card" data-testid="auth-admin-denied">
        <p className="muted">{ta.adminRequiredMsg}</p>
      </section>
    );
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 18 }}>
      {error && (
        <div className="error-banner" role="alert">
          {error}
        </div>
      )}
      {notice && (
        <div className="banner banner-ok" role="status">
          {notice}
        </div>
      )}

      {mode === 'users' ? (
        <>
          <section className="ash-card" data-testid="admin-users-section">
            <h2>{ta.usersHeading}</h2>
            <form className="form-grid" onSubmit={handleCreateUser} data-testid="create-user-form">
              <label>
                Username
                <input
                  required
                  value={newUsername}
                  onChange={(e) => setNewUsername(e.target.value)}
                  placeholder="j.smith"
                  data-testid="new-user-username"
                />
              </label>
              <label>
                Display Name
                <input
                  required
                  value={newDisplayName}
                  onChange={(e) => setNewDisplayName(e.target.value)}
                  placeholder="Jane Smith"
                  data-testid="new-user-display"
                />
              </label>
              <label>
                Email
                <input
                  type="email"
                  value={newEmail}
                  onChange={(e) => setNewEmail(e.target.value)}
                  placeholder="jane@bambuchabank.example"
                  data-testid="new-user-email"
                />
              </label>
              <label>
                Password (12+ chars)
                <input
                  type="password"
                  required
                  minLength={12}
                  value={newPassword}
                  onChange={(e) => setNewPassword(e.target.value)}
                  data-testid="new-user-password"
                />
              </label>
              <label>
                System Role
                <select
                  value={newRole}
                  onChange={(e) => setNewRole(e.target.value)}
                  data-testid="new-user-role"
                >
                  {roles.map((r) => (
                    <option key={r.roleKey} value={r.roleKey}>
                      {r.displayName}
                    </option>
                  ))}
                </select>
              </label>
              <div style={{ display: 'flex', alignItems: 'flex-end' }}>
                <button
                  type="submit"
                  className="btn-primary"
                  disabled={busy}
                  data-testid="create-user-submit"
                >
                  {ta.createUserBtn}
                </button>
              </div>
            </form>

            <div style={{ overflowX: 'auto', marginTop: 16 }}>
              <table className="ash-table" data-testid="admin-users-table">
                <thead>
                  <tr>
                    <th>Username</th>
                    <th>Display Name</th>
                    <th>Source</th>
                    <th>System Role</th>
                    <th>Status</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {users.map((u) => (
                    <tr key={u.id}>
                      <td>
                        <code>{u.username}</code>
                        {u.isEmergencyAdmin && (
                          <span className="ash-badge ash-badge-warn" style={{ marginLeft: 6 }}>
                            {ta.emergencyAdminBadge}
                          </span>
                        )}
                      </td>
                      <td>{u.displayName}</td>
                      <td>{u.authSource}</td>
                      <td>
                        <select
                          aria-label={`Role for ${u.username}`}
                          value={u.systemRole}
                          disabled={busy}
                          onChange={(e) => void handleChangeUserRole(u, e.target.value)}
                        >
                          {roles.map((r) => (
                            <option key={r.roleKey} value={r.roleKey}>
                              {r.displayName}
                            </option>
                          ))}
                        </select>
                      </td>
                      <td>
                        <span className={`ash-badge ${u.isActive ? 'ash-badge-ok' : 'ash-badge-warn'}`}>
                          {u.isActive ? ta.activeBadge : ta.disabledBadge}
                        </span>
                      </td>
                      <td>
                        <button type="button" disabled={busy} onClick={() => void handleToggleUserActive(u)}>
                          {u.isActive ? ta.disableBtn : ta.enableBtn}
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          <section className="ash-card" data-testid="admin-roles-section">
            <h2>{ta.rolesHeading}</h2>
            <div style={{ overflowX: 'auto' }}>
              <table className="ash-table">
                <thead>
                  <tr>
                    <th>Role</th>
                    <th>Default Workspace</th>
                    <th>Clearance</th>
                    <th>Edit</th>
                    <th>Publish</th>
                    <th>Integrations</th>
                    <th>Audit</th>
                    <th>Reveal</th>
                  </tr>
                </thead>
                <tbody>
                  {roles.map((r) => (
                    <tr key={r.roleKey}>
                      <td>
                        <strong>{r.displayName}</strong>
                        <div className="muted" style={{ fontSize: 12 }}>
                          {r.description}
                        </div>
                      </td>
                      <td>{r.defaultWorkspaceRole}</td>
                      <td>{r.defaultClearance}</td>
                      <td>{r.canEditArchitecture ? 'Yes' : 'No'}</td>
                      <td>{r.canPublishArchitecture ? 'Yes' : 'No'}</td>
                      <td>{r.canManageIntegrations ? 'Yes' : 'No'}</td>
                      <td>{r.canReadAudit ? 'Yes' : 'No'}</td>
                      <td>{r.canRevealSensitive ? 'Yes' : 'No'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        </>
      ) : (
        <>
          {authSettings && (
            <section className="ash-card" data-testid="admin-auth-methods-section">
              <h2>{ta.authMethodsHeading}</h2>
              <form className="form-grid" onSubmit={handleSaveAuthSettings}>
                <label className="inline-row" style={{ flexDirection: 'row' }}>
                  <input
                    type="checkbox"
                    checked={authSettings.localAccountsEnabled}
                    onChange={(e) =>
                      setAuthSettings({ ...authSettings, localAccountsEnabled: e.target.checked })
                    }
                  />
                  <span>Local Accounts</span>
                </label>
                <label className="inline-row" style={{ flexDirection: 'row' }}>
                  <input
                    type="checkbox"
                    checked={authSettings.ldapEnabled}
                    onChange={(e) => setAuthSettings({ ...authSettings, ldapEnabled: e.target.checked })}
                  />
                  <span>Active Directory (LDAP / LDAPS)</span>
                </label>
                <label className="inline-row" style={{ flexDirection: 'row' }}>
                  <input
                    type="checkbox"
                    checked={authSettings.oidcEnabled}
                    onChange={(e) => setAuthSettings({ ...authSettings, oidcEnabled: e.target.checked })}
                  />
                  <span>Corporate OIDC SSO</span>
                </label>
                <label>
                  Session TTL (hours)
                  <input
                    type="number"
                    min={1}
                    max={72}
                    value={authSettings.sessionTtlHours}
                    onChange={(e) =>
                      setAuthSettings({ ...authSettings, sessionTtlHours: Number(e.target.value) })
                    }
                  />
                </label>
                <div className="full">
                  <button type="submit" className="btn-primary" disabled={busy}>
                    {ta.saveSettingsBtn}
                  </button>
                </div>
              </form>
            </section>
          )}

          <section className="ash-card" data-testid="admin-ldap-config-section">
            <h2>{ta.ldapHeading}</h2>
            <p className="muted">{ta.secretProtectedHint}</p>
            <form className="form-grid" onSubmit={handleSaveLdap}>
              <label className="inline-row" style={{ flexDirection: 'row' }}>
                <input
                  type="checkbox"
                  checked={ldapEnabled}
                  onChange={(e) => setLdapEnabled(e.target.checked)}
                  data-testid="ldap-enabled-checkbox"
                />
                <span>Enable Active Directory / LDAP</span>
              </label>
              <label>
                LDAP Hostname
                <input
                  value={ldapHost}
                  onChange={(e) => setLdapHost(e.target.value)}
                  placeholder="ad.bambuchabank.local"
                  data-testid="ldap-host"
                />
              </label>
              <label>
                Port
                <input
                  type="number"
                  value={ldapPort}
                  onChange={(e) => setLdapPort(Number(e.target.value))}
                  data-testid="ldap-port"
                />
              </label>
              <label>
                Transport Security
                <select
                  value={ldapSecMode}
                  onChange={(e) => setLdapSecMode(e.target.value)}
                  data-testid="ldap-security-mode"
                >
                  <option value="LDAPS">LDAPS (TLS)</option>
                  <option value="StartTLS">StartTLS</option>
                  <option value="None">Plain LDAP (Isolated Test Only)</option>
                </select>
              </label>
              <label>
                Base DN
                <input
                  value={ldapBaseDn}
                  onChange={(e) => setLdapBaseDn(e.target.value)}
                  placeholder="dc=bambuchabank,dc=local"
                  data-testid="ldap-base-dn"
                />
              </label>
              <label>
                User Search Base
                <input
                  value={ldapUserBase}
                  onChange={(e) => setLdapUserBase(e.target.value)}
                  placeholder="ou=Users,dc=bambuchabank,dc=local"
                />
              </label>
              <label>
                Group Search Base
                <input
                  value={ldapGroupBase}
                  onChange={(e) => setLdapGroupBase(e.target.value)}
                  placeholder="ou=Groups,dc=bambuchabank,dc=local"
                />
              </label>
              <label>
                Bind Account DN
                <input
                  value={ldapBindDn}
                  onChange={(e) => setLdapBindDn(e.target.value)}
                  placeholder="cn=svc-explorer,dc=bambuchabank,dc=local"
                />
              </label>
              <label>
                Bind Secret (or env:VAR_NAME){' '}
                {ldapConfig?.hasBindSecret ? `[${ldapConfig.bindSecretRedacted}]` : ''}
                <input
                  type="password"
                  value={ldapBindSecret}
                  onChange={(e) => setLdapBindSecret(e.target.value)}
                  placeholder="Leave blank to keep existing"
                />
              </label>
              <label>
                User Search Filter
                <input value={ldapUserFilter} onChange={(e) => setLdapUserFilter(e.target.value)} />
              </label>
              <label>
                Group Search Filter
                <input value={ldapGroupFilter} onChange={(e) => setLdapGroupFilter(e.target.value)} />
              </label>
              <label>
                Username Attribute
                <input value={ldapUsernameAttr} onChange={(e) => setLdapUsernameAttr(e.target.value)} />
              </label>
              <label>
                Display Name Attribute
                <input value={ldapDisplayAttr} onChange={(e) => setLdapDisplayAttr(e.target.value)} />
              </label>
              <label>
                Email Attribute
                <input value={ldapEmailAttr} onChange={(e) => setLdapEmailAttr(e.target.value)} />
              </label>
              <label>
                Group Membership Attribute
                <input value={ldapMemberAttr} onChange={(e) => setLdapMemberAttr(e.target.value)} />
              </label>
              <label className="full">
                Allowed AD Groups (comma-separated CNs or DNs)
                <input
                  value={ldapAllowedGroupsText}
                  onChange={(e) => setLdapAllowedGroupsText(e.target.value)}
                  placeholder="Infra-Architects, Infra-Viewers"
                />
              </label>
              <label>
                Connect Timeout (s)
                <input
                  type="number"
                  min={1}
                  max={60}
                  value={ldapConnectTimeout}
                  onChange={(e) => setLdapConnectTimeout(Number(e.target.value))}
                />
              </label>
              <label>
                Search Timeout (s)
                <input
                  type="number"
                  min={1}
                  max={120}
                  value={ldapSearchTimeout}
                  onChange={(e) => setLdapSearchTimeout(Number(e.target.value))}
                />
              </label>
              <label>
                Sync Schedule Interval (minutes, 0 = manual)
                <input
                  type="number"
                  min={0}
                  max={1440}
                  value={ldapSyncInterval}
                  onChange={(e) => setLdapSyncInterval(Number(e.target.value))}
                />
              </label>
              <div className="full">
                <button type="submit" className="btn-primary" disabled={busy} data-testid="ldap-save-btn">
                  {ta.saveLdapBtn}
                </button>
              </div>
            </form>
          </section>

          <section className="ash-card" data-testid="admin-ldap-actions-section">
            <h2>{ta.ldapActionsHeading}</h2>
            <div className="inline-row" style={{ gap: 8, marginBottom: 12 }}>
              <button
                type="button"
                disabled={busy}
                onClick={() => void handleTestConnection()}
                data-testid="ldap-test-conn-btn"
              >
                {ta.testConnectionBtn}
              </button>
              <button type="button" disabled={busy} onClick={() => void handlePreviewUsers()}>
                {ta.previewUsersBtn}
              </button>
              <button type="button" disabled={busy} onClick={() => void handlePreviewGroups()}>
                {ta.previewGroupsBtn}
              </button>
              <button
                type="button"
                className="btn-primary"
                disabled={busy}
                onClick={() => void handleRunSync()}
                data-testid="ldap-sync-btn"
              >
                {ta.runSyncBtn}
              </button>
            </div>

            {connResult && (
              <div className={`banner ${connResult.success ? 'banner-ok' : ''}`} role="status">
                {connResult.success ? 'OK' : 'Failed'} ({connResult.securityMode}, {connResult.elapsedMs}ms):{' '}
                {connResult.message}
              </div>
            )}

            <form className="inline-row" onSubmit={handleTestAuth} style={{ marginTop: 12, gap: 8 }}>
              <input
                placeholder="AD Username"
                value={testAuthUser}
                onChange={(e) => setTestAuthUser(e.target.value)}
                required
              />
              <input
                type="password"
                placeholder="AD Password"
                value={testAuthPass}
                onChange={(e) => setTestAuthPass(e.target.value)}
                required
              />
              <button type="submit" disabled={busy}>
                {ta.testAuthBtn}
              </button>
            </form>
            {authResult && (
              <p className="muted" style={{ marginTop: 8 }}>
                Auth: <strong>{String(authResult.authenticated)}</strong> · Allowed:{' '}
                <strong>{String(authResult.allowedByGroupPolicy)}</strong> · Role:{' '}
                <code>{authResult.resolvedSystemRole}</code> — {authResult.message}
              </p>
            )}

            {previewUsers && (
              <div style={{ marginTop: 12 }}>
                <strong>Preview Users ({previewUsers.length})</strong>
                <ul>
                  {previewUsers.map((pu) => (
                    <li key={pu.dn}>
                      <code>{pu.username}</code> ({pu.displayName}) → {pu.resolvedSystemRole} [
                      {pu.allowedByPolicy ? 'Allowed' : 'Blocked'}]
                    </li>
                  ))}
                </ul>
              </div>
            )}
            {previewGroups && (
              <div style={{ marginTop: 12 }}>
                <strong>Preview Groups ({previewGroups.length})</strong>
                <ul>
                  {previewGroups.map((pg) => (
                    <li key={pg.dn}>
                      <strong>{pg.name}</strong> (<code>{pg.dn}</code>) — {pg.memberCount} members
                    </li>
                  ))}
                </ul>
              </div>
            )}
          </section>

          <section className="ash-card" data-testid="admin-ldap-mappings-section">
            <h2>{ta.ldapMappingsHeading}</h2>
            <form className="form-grid" onSubmit={handleAddMapping}>
              <label>
                AD Group CN or DN
                <input
                  required
                  value={mapGroup}
                  onChange={(e) => setMapGroup(e.target.value)}
                  placeholder="Infra-Architects"
                />
              </label>
              <label>
                System Role
                <select value={mapSystemRole} onChange={(e) => setMapSystemRole(e.target.value)}>
                  {roles.map((r) => (
                    <option key={r.roleKey} value={r.roleKey}>
                      {r.displayName}
                    </option>
                  ))}
                </select>
              </label>
              <label>
                Workspace Key (* = all)
                <input value={mapWorkspaceKey} onChange={(e) => setMapWorkspaceKey(e.target.value)} />
              </label>
              <label>
                Workspace Role
                <select value={mapWorkspaceRole} onChange={(e) => setMapWorkspaceRole(e.target.value)}>
                  <option value="Viewer">Viewer</option>
                  <option value="Editor">Editor</option>
                  <option value="Admin">Admin</option>
                </select>
              </label>
              <label>
                Clearance
                <select value={mapClearance} onChange={(e) => setMapClearance(e.target.value)}>
                  <option value="Internal">Internal</option>
                  <option value="Restricted">Restricted</option>
                  <option value="HighlyRestricted">HighlyRestricted</option>
                </select>
              </label>
              <div style={{ display: 'flex', alignItems: 'flex-end' }}>
                <button type="submit" className="btn-primary" disabled={busy}>
                  {ta.addMappingBtn}
                </button>
              </div>
            </form>

            {mappings.length > 0 && (
              <table className="ash-table" style={{ marginTop: 12 }}>
                <thead>
                  <tr>
                    <th>AD Group</th>
                    <th>System Role</th>
                    <th>Workspace</th>
                    <th>Clearance</th>
                    <th />
                  </tr>
                </thead>
                <tbody>
                  {mappings.map((m) => (
                    <tr key={m.id}>
                      <td>{m.groupIdentifier}</td>
                      <td>{m.systemRole}</td>
                      <td>
                        {m.workspaceKey} ({m.workspaceRole})
                      </td>
                      <td>{m.clearance}</td>
                      <td>
                        <button type="button" onClick={() => void handleDeleteMapping(m.id)}>
                          {ta.deleteBtn}
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>

          <section className="ash-card" data-testid="admin-ldap-history-section">
            <h2>{ta.ldapSyncHistoryHeading}</h2>
            {syncHistory.length === 0 ? (
              <p className="muted">No synchronization runs recorded yet.</p>
            ) : (
              <div style={{ overflowX: 'auto' }}>
                <table className="ash-table">
                  <thead>
                    <tr>
                      <th>Started</th>
                      <th>Trigger</th>
                      <th>Status</th>
                      <th>Scanned / Created / Updated / Disabled</th>
                      <th>Notes</th>
                    </tr>
                  </thead>
                  <tbody>
                    {syncHistory.map((run) => (
                      <tr key={run.id}>
                        <td>{new Date(run.startedAtUtc).toLocaleString()}</td>
                        <td>{run.triggerMode}</td>
                        <td>{run.status}</td>
                        <td>
                          {run.usersScanned} / {run.usersCreated} / {run.usersUpdated} / {run.usersDisabled}
                        </td>
                        <td>{run.errorSummary || '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </>
      )}
    </div>
  );
}
