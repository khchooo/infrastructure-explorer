import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { adminAuthApi } from '../api/client';
import { AdminAuthUsersPanel } from './AdminAuthUsersPanel';

describe('Stage 3 — AdminAuthUsersPanel (Users, Roles & Active Directory / LDAP)', () => {
  afterEach(() => {
    cleanup();
    vi.restoreAllMocks();
  });

  it('renders Users & Built-in Roles and creates a local user', async () => {
    vi.spyOn(adminAuthApi, 'listRoles').mockResolvedValue([
      {
        roleKey: 'SystemAdministrator',
        displayName: 'System Administrator',
        description: 'Full platform admin',
        defaultWorkspaceRole: 'Admin',
        defaultClearance: 'HighlyRestricted',
        canManageUsersAndAuth: true,
        canEditArchitecture: true,
        canPublishArchitecture: true,
        canManageIntegrations: true,
        canRunSimulation: true,
        canReadAudit: true,
        canRevealSensitive: true,
      },
      {
        roleKey: 'Viewer',
        displayName: 'Viewer',
        description: 'Read-only access',
        defaultWorkspaceRole: 'Viewer',
        defaultClearance: 'Internal',
        canManageUsersAndAuth: false,
        canEditArchitecture: false,
        canPublishArchitecture: false,
        canManageIntegrations: false,
        canRunSimulation: false,
        canReadAudit: false,
        canRevealSensitive: false,
      },
    ]);
    vi.spyOn(adminAuthApi, 'listUsers').mockResolvedValue([
      {
        id: '11111111-1111-1111-1111-111111111111',
        username: 'sysadmin',
        displayName: 'System Admin',
        email: 'admin@bambuchabank.example',
        systemRole: 'SystemAdministrator',
        authSource: 'Local',
        externalDn: null,
        isEmergencyAdmin: true,
        isActive: true,
        ldapGroups: [],
        workspaceOverrides: [],
        createdAtUtc: '2026-12-30T00:00:00Z',
        lastLoginAtUtc: null,
      },
    ]);
    const createSpy = vi.spyOn(adminAuthApi, 'createUser').mockResolvedValue({
      id: '22222222-2222-2222-2222-222222222222',
      username: 'j.smith',
      displayName: 'Jane Smith',
      email: 'jane@bambuchabank.example',
      systemRole: 'Viewer',
      authSource: 'Local',
      externalDn: null,
      isEmergencyAdmin: false,
      isActive: true,
      ldapGroups: [],
      workspaceOverrides: [],
      createdAtUtc: '2026-12-30T00:00:00Z',
      lastLoginAtUtc: null,
    });

    render(<AdminAuthUsersPanel user="admin-sec" mode="users" />);

    await waitFor(() => expect(screen.getByTestId('admin-users-table')).toBeTruthy());
    expect(screen.getByText('sysadmin')).toBeTruthy();

    fireEvent.change(screen.getByTestId('new-user-username'), { target: { value: 'j.smith' } });
    fireEvent.change(screen.getByTestId('new-user-display'), { target: { value: 'Jane Smith' } });
    fireEvent.change(screen.getByTestId('new-user-password'), { target: { value: 'Strong!Password2026' } });
    fireEvent.submit(screen.getByTestId('create-user-form'));

    await waitFor(() => expect(createSpy).toHaveBeenCalledTimes(1));
  });

  it('renders Authentication & LDAP configuration and triggers Test Connection', async () => {
    vi.spyOn(adminAuthApi, 'listRoles').mockResolvedValue([]);
    vi.spyOn(adminAuthApi, 'getAuthSettings').mockResolvedValue({
      localAccountsEnabled: true,
      ldapEnabled: true,
      oidcEnabled: false,
      oidcAuthority: '',
      oidcAudience: '',
      oidcRequireHttps: true,
      sessionTtlHours: 12,
      updatedAtUtc: '2026-12-30T00:00:00Z',
      updatedBy: 'local:sysadmin',
    });
    vi.spyOn(adminAuthApi, 'getLdapConfig').mockResolvedValue({
      enabled: true,
      host: 'ad.bambuchabank.local',
      port: 636,
      securityMode: 'LDAPS',
      hasTrustedCaPem: false,
      baseDn: 'dc=bambuchabank,dc=local',
      userSearchBase: 'ou=Users,dc=bambuchabank,dc=local',
      groupSearchBase: 'ou=Groups,dc=bambuchabank,dc=local',
      bindDn: 'cn=svc-bind,dc=bambuchabank,dc=local',
      hasBindSecret: true,
      bindSecretRedacted: '******** (encrypted)',
      userSearchFilter: '(&(objectClass=user)(sAMAccountName={username}))',
      groupSearchFilter: '(objectClass=group)',
      usernameAttribute: 'sAMAccountName',
      displayNameAttribute: 'displayName',
      emailAttribute: 'mail',
      groupMembershipAttribute: 'memberOf',
      allowedGroups: ['Infra-Architects'],
      connectTimeoutSeconds: 5,
      searchTimeoutSeconds: 10,
      syncIntervalMinutes: 60,
      lastSyncAtUtc: null,
      lastSyncStatus: null,
      updatedAtUtc: '2026-12-30T00:00:00Z',
      updatedBy: 'local:sysadmin',
    });
    vi.spyOn(adminAuthApi, 'listLdapRoleMappings').mockResolvedValue([]);
    vi.spyOn(adminAuthApi, 'listLdapSyncHistory').mockResolvedValue([]);
    const testConnSpy = vi.spyOn(adminAuthApi, 'testLdapConnection').mockResolvedValue({
      success: true,
      elapsedMs: 14,
      securityMode: 'LDAPS',
      message: 'Connected and bound successfully.',
    });

    render(<AdminAuthUsersPanel user="admin-sec" mode="ldap" />);

    await waitFor(() => expect(screen.getByTestId('admin-ldap-config-section')).toBeTruthy());
    fireEvent.click(screen.getByTestId('ldap-test-conn-btn'));

    await waitFor(() => expect(testConnSpy).toHaveBeenCalledTimes(1));
    expect(screen.getByText(/Connected and bound successfully/)).toBeTruthy();
  });
});
