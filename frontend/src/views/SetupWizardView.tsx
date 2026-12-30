import { type FormEvent, useEffect, useState } from 'react';
import { setAccessToken } from '../api/authSession';
import { ApiClientError, setupApi } from '../api/client';
import type { SetupStatusDto } from '../api/types';
import { type Locale, LocaleSwitcher, useLocale } from '../i18n/locales';
import { useTheme } from '../theme';

const COMMON_TIMEZONES = [
  'UTC',
  'Asia/Yerevan',
  'Europe/London',
  'Europe/Berlin',
  'Europe/Moscow',
  'America/New_York',
  'Asia/Dubai',
];

export default function SetupWizardView({
  initialStatus,
  onCompleted,
}: {
  initialStatus?: SetupStatusDto | null;
  onCompleted?: () => void;
}) {
  const { locale, setLocale, messages } = useLocale();
  const { theme, toggleTheme } = useTheme();
  const t = messages.setup;
  const tc = messages.common;

  const [status, setStatus] = useState<SetupStatusDto | null>(initialStatus ?? null);
  const [loading, setLoading] = useState(!initialStatus);
  const [step, setStep] = useState<1 | 2>(1);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [installToken, setInstallToken] = useState('');
  const [organizationName, setOrganizationName] = useState('');
  const [defaultLanguage, setDefaultLanguage] = useState<Locale>(locale);
  const [timezone, setTimezone] = useState('Asia/Yerevan');
  const [defaultWorkspaceKey, setDefaultWorkspaceKey] = useState('CORE');
  const [defaultWorkspaceName, setDefaultWorkspaceName] = useState('Core Infrastructure');

  const [adminUsername, setAdminUsername] = useState('admin');
  const [adminDisplayName, setAdminDisplayName] = useState('System Administrator');
  const [adminEmail, setAdminEmail] = useState('');
  const [adminPassword, setAdminPassword] = useState('');
  const [adminPasswordConfirm, setAdminPasswordConfirm] = useState('');

  useEffect(() => {
    if (initialStatus) return;
    let active = true;
    setupApi
      .getStatus()
      .then((res) => {
        if (active) setStatus(res);
      })
      .catch((err: unknown) => {
        if (active) setError(err instanceof Error ? err.message : 'Unable to load setup status.');
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [initialStatus]);

  const handleNextStep = (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    setStep(2);
  };

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);

    if (adminPassword !== adminPasswordConfirm) {
      setError(t.passwordMismatchError);
      return;
    }

    setSubmitting(true);
    try {
      const session = await setupApi.completeSetup({
        installToken: installToken.trim(),
        organizationName: organizationName.trim(),
        defaultLanguage,
        timezone: timezone.trim() || 'UTC',
        defaultWorkspaceKey: defaultWorkspaceKey.trim().toUpperCase() || 'CORE',
        defaultWorkspaceName: defaultWorkspaceName.trim() || 'Core Infrastructure',
        adminUsername: adminUsername.trim(),
        adminDisplayName: adminDisplayName.trim(),
        adminEmail: adminEmail.trim(),
        adminPassword,
      });

      setAccessToken(session.accessToken);
      setLocale(defaultLanguage);
      if (onCompleted) {
        onCompleted();
      } else {
        window.location.assign('/');
      }
    } catch (err) {
      if (err instanceof ApiClientError) {
        setError(err.message);
      } else {
        setError(err instanceof Error ? err.message : 'Setup failed.');
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="auth-page" data-theme={theme}>
      <header className="auth-page-bar">
        <div className="auth-brand">
          <span className="ash-brandmark" aria-hidden="true">
            <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
              <title>Infrastructure Explorer</title>
              <rect x="9" y="3" width="6" height="4" rx="1" />
              <rect x="3" y="17" width="6" height="4" rx="1" />
              <rect x="15" y="17" width="6" height="4" rx="1" />
              <path d="M12 7v5M6 17v-3a2 2 0 0 1 2-2h8a2 2 0 0 1 2 2v3" />
            </svg>
          </span>
          <strong>{tc.appTitle}</strong>
          <span className="ash-badge ash-badge-info">{t.badge}</span>
        </div>
        <div className="inline-row" style={{ gap: 8 }}>
          <LocaleSwitcher locale={locale} onChange={setLocale} label={tc.languageLabel} />
          <button
            type="button"
            data-testid="theme-toggle"
            aria-label={theme === 'light' ? messages.shell.switchToDark : messages.shell.switchToLight}
            onClick={toggleTheme}
          >
            {theme === 'light' ? '☾' : '☀'}
          </button>
        </div>
      </header>

      <main className="auth-card" data-testid="setup-wizard-card">
        {loading ? (
          <p role="status">{tc.loading}</p>
        ) : status && !status.setupRequired ? (
          <section data-testid="setup-already-completed">
            <h1>{t.alreadyCompletedTitle}</h1>
            <p className="muted">{t.alreadyCompletedBody}</p>
            <div className="inline-row" style={{ gap: 10, marginTop: 18 }}>
              <a className="btn-primary" href="/login" data-testid="setup-go-login">
                {t.goToLoginBtn}
              </a>
              <a className="btn-secondary" href="/">
                {t.goToAppBtn}
              </a>
            </div>
          </section>
        ) : (
          <>
            <h1>{t.pageTitle}</h1>
            <p className="muted">{t.pageSubtitle}</p>

            <div className="auth-steps" role="tablist" aria-label={t.pageTitle}>
              <span className={`auth-step${step === 1 ? ' active' : ''}`} data-testid="setup-step-1-tab">
                {t.step1Title}
              </span>
              <span className={`auth-step${step === 2 ? ' active' : ''}`} data-testid="setup-step-2-tab">
                {t.step2Title}
              </span>
            </div>

            {error && (
              <div className="error-banner" role="alert" data-testid="setup-error-banner">
                {error}
              </div>
            )}

            {step === 1 ? (
              <form className="auth-form" onSubmit={handleNextStep} data-testid="setup-step-1-form">
                <label className="form-field">
                  <span>{t.installTokenLabel}</span>
                  <input
                    type="password"
                    required
                    autoComplete="off"
                    placeholder={t.installTokenPlaceholder}
                    value={installToken}
                    onChange={(e) => setInstallToken(e.target.value)}
                    data-testid="setup-install-token"
                  />
                  <small className="muted">{t.installTokenHint}</small>
                </label>

                <label className="form-field">
                  <span>{t.orgNameLabel}</span>
                  <input
                    type="text"
                    required
                    minLength={2}
                    maxLength={160}
                    placeholder={t.orgNamePlaceholder}
                    value={organizationName}
                    onChange={(e) => setOrganizationName(e.target.value)}
                    data-testid="setup-org-name"
                  />
                </label>

                <div className="auth-grid-2">
                  <label className="form-field">
                    <span>{t.defaultLanguageLabel}</span>
                    <select
                      value={defaultLanguage}
                      onChange={(e) => {
                        const next = e.target.value as Locale;
                        setDefaultLanguage(next);
                        setLocale(next);
                      }}
                      data-testid="setup-default-language"
                    >
                      <option value="en">English (EN)</option>
                      <option value="hy">Հայերեն (HY)</option>
                      <option value="ru">Русский (RU)</option>
                    </select>
                  </label>

                  <label className="form-field">
                    <span>{t.timezoneLabel}</span>
                    <select
                      value={timezone}
                      onChange={(e) => setTimezone(e.target.value)}
                      data-testid="setup-timezone"
                    >
                      {COMMON_TIMEZONES.map((tz) => (
                        <option key={tz} value={tz}>
                          {tz}
                        </option>
                      ))}
                    </select>
                  </label>
                </div>

                <div className="auth-grid-2">
                  <label className="form-field">
                    <span>{t.workspaceKeyLabel}</span>
                    <input
                      type="text"
                      required
                      minLength={2}
                      maxLength={32}
                      value={defaultWorkspaceKey}
                      onChange={(e) => setDefaultWorkspaceKey(e.target.value.toUpperCase())}
                      data-testid="setup-workspace-key"
                    />
                  </label>

                  <label className="form-field">
                    <span>{t.workspaceNameLabel}</span>
                    <input
                      type="text"
                      required
                      minLength={2}
                      maxLength={160}
                      value={defaultWorkspaceName}
                      onChange={(e) => setDefaultWorkspaceName(e.target.value)}
                      data-testid="setup-workspace-name"
                    />
                  </label>
                </div>

                <div className="auth-actions">
                  <span className="muted" style={{ fontSize: 12 }}>
                    {t.securityNote}
                  </span>
                  <button type="submit" className="btn-primary" data-testid="setup-next-btn">
                    {t.nextStepBtn}
                  </button>
                </div>
              </form>
            ) : (
              <form className="auth-form" onSubmit={handleSubmit} data-testid="setup-step-2-form">
                <div className="auth-grid-2">
                  <label className="form-field">
                    <span>{t.adminUsernameLabel}</span>
                    <input
                      type="text"
                      required
                      minLength={3}
                      maxLength={64}
                      autoComplete="username"
                      placeholder={t.adminUsernamePlaceholder}
                      value={adminUsername}
                      onChange={(e) => setAdminUsername(e.target.value)}
                      data-testid="setup-admin-username"
                    />
                  </label>

                  <label className="form-field">
                    <span>{t.adminDisplayNameLabel}</span>
                    <input
                      type="text"
                      required
                      minLength={2}
                      maxLength={160}
                      placeholder={t.adminDisplayNamePlaceholder}
                      value={adminDisplayName}
                      onChange={(e) => setAdminDisplayName(e.target.value)}
                      data-testid="setup-admin-display-name"
                    />
                  </label>
                </div>

                <label className="form-field">
                  <span>{t.adminEmailLabel}</span>
                  <input
                    type="email"
                    maxLength={200}
                    placeholder={t.adminEmailPlaceholder}
                    value={adminEmail}
                    onChange={(e) => setAdminEmail(e.target.value)}
                    data-testid="setup-admin-email"
                  />
                </label>

                <div className="auth-grid-2">
                  <label className="form-field">
                    <span>{t.adminPasswordLabel}</span>
                    <input
                      type="password"
                      required
                      minLength={12}
                      autoComplete="new-password"
                      value={adminPassword}
                      onChange={(e) => setAdminPassword(e.target.value)}
                      data-testid="setup-admin-password"
                    />
                  </label>

                  <label className="form-field">
                    <span>{t.adminPasswordConfirmLabel}</span>
                    <input
                      type="password"
                      required
                      minLength={12}
                      autoComplete="new-password"
                      value={adminPasswordConfirm}
                      onChange={(e) => setAdminPasswordConfirm(e.target.value)}
                      data-testid="setup-admin-password-confirm"
                    />
                  </label>
                </div>
                <small className="muted">{t.passwordPolicyHint}</small>

                <div className="auth-actions">
                  <button
                    type="button"
                    className="btn-secondary"
                    onClick={() => {
                      setError(null);
                      setStep(1);
                    }}
                    data-testid="setup-prev-btn"
                  >
                    {t.prevStepBtn}
                  </button>
                  <button
                    type="submit"
                    className="btn-primary"
                    disabled={submitting}
                    data-testid="setup-complete-btn"
                  >
                    {submitting ? t.completingBtn : t.completeBtn}
                  </button>
                </div>
              </form>
            )}
          </>
        )}
      </main>
    </div>
  );
}
