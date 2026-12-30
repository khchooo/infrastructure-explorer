import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { clearAccessToken, getAccessToken } from '../api/authSession';
import { setupApi } from '../api/client';
import LoginView from './LoginView';
import SetupWizardView from './SetupWizardView';

describe('Stage 2 — First-Time Setup Wizard & Local Login Views', () => {
  afterEach(() => {
    cleanup();
    clearAccessToken();
    vi.restoreAllMocks();
  });

  it('completes the 2-step protected Setup Wizard and stores session token', async () => {
    const completeSpy = vi.spyOn(setupApi, 'completeSetup').mockResolvedValue({
      accessToken: 'ie_sess_test_token_12345',
      expiresAtUtc: '2026-12-31T00:00:00Z',
      userId: 'local:sysadmin',
      username: 'sysadmin',
      displayName: 'System Admin',
      systemRole: 'SystemAdministrator',
      organizationName: 'Bambuchabank Clean',
      defaultLanguage: 'en',
      timezone: 'Asia/Yerevan',
    });

    const onCompleted = vi.fn();
    render(
      <SetupWizardView
        initialStatus={{
          setupRequired: true,
          setupCompleted: false,
          organizationName: '',
          defaultLanguage: 'en',
          timezone: 'UTC',
          defaultWorkspaceId: null,
          demoImportAllowed: false,
          hasExistingCatalogData: false,
          setupCompletedAtUtc: null,
        }}
        onCompleted={onCompleted}
      />,
    );

    fireEvent.change(screen.getByTestId('setup-install-token'), {
      target: { value: 'ie_setup_valid_token' },
    });
    fireEvent.change(screen.getByTestId('setup-org-name'), { target: { value: 'Bambuchabank Clean' } });
    fireEvent.submit(screen.getByTestId('setup-step-1-form'));

    await waitFor(() => expect(screen.getByTestId('setup-step-2-form')).toBeTruthy());

    fireEvent.change(screen.getByTestId('setup-admin-username'), { target: { value: 'sysadmin' } });
    fireEvent.change(screen.getByTestId('setup-admin-display-name'), { target: { value: 'System Admin' } });
    fireEvent.change(screen.getByTestId('setup-admin-password'), {
      target: { value: 'Strong!Password2026' },
    });
    fireEvent.change(screen.getByTestId('setup-admin-password-confirm'), {
      target: { value: 'Strong!Password2026' },
    });
    fireEvent.submit(screen.getByTestId('setup-step-2-form'));

    await waitFor(() => expect(completeSpy).toHaveBeenCalledTimes(1));
    expect(onCompleted).toHaveBeenCalledTimes(1);
    expect(getAccessToken()).toBe('ie_sess_test_token_12345');
  });

  it('blocks setup wizard reuse when setup is already completed', () => {
    render(
      <SetupWizardView
        initialStatus={{
          setupRequired: false,
          setupCompleted: true,
          organizationName: 'Bambuchabank Clean',
          defaultLanguage: 'en',
          timezone: 'UTC',
          defaultWorkspaceId: '11111111-1111-1111-1111-111111111101',
          demoImportAllowed: false,
          hasExistingCatalogData: false,
          setupCompletedAtUtc: '2026-12-30T10:00:00Z',
        }}
      />,
    );

    expect(screen.getByTestId('setup-already-completed')).toBeTruthy();
    expect(screen.queryByTestId('setup-step-1-form')).toBeNull();
  });

  it('authenticates a local user on LoginView and stores the returned session token', async () => {
    const loginSpy = vi.spyOn(setupApi, 'login').mockResolvedValue({
      accessToken: 'ie_sess_login_token_67890',
      expiresAtUtc: '2026-12-31T00:00:00Z',
      userId: 'local:sysadmin',
      username: 'sysadmin',
      displayName: 'System Admin',
      systemRole: 'SystemAdministrator',
      organizationName: 'Bambuchabank Clean',
      defaultLanguage: 'en',
      timezone: 'UTC',
    });

    const onAuthenticated = vi.fn();
    render(<LoginView onAuthenticated={onAuthenticated} />);

    fireEvent.change(screen.getByTestId('login-username'), { target: { value: 'sysadmin' } });
    fireEvent.change(screen.getByTestId('login-password'), { target: { value: 'Strong!Password2026' } });
    fireEvent.submit(screen.getByTestId('login-form'));

    await waitFor(() => expect(loginSpy).toHaveBeenCalledTimes(1));
    expect(onAuthenticated).toHaveBeenCalledTimes(1);
    expect(getAccessToken()).toBe('ie_sess_login_token_67890');
  });
});
