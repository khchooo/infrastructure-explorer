import { type FormEvent, useState } from 'react';
import { type AuthConfigDto, setAccessToken } from '../api/authSession';
import { ApiClientError, setupApi } from '../api/client';
import { LocaleSwitcher, useLocale } from '../i18n/locales';
import { useTheme } from '../theme';

export default function LoginView({
  authConfig,
  onAuthenticated,
}: {
  authConfig?: AuthConfigDto | null;
  onAuthenticated?: () => void;
}) {
  const { locale, setLocale, messages } = useLocale();
  const { theme, toggleTheme } = useTheme();
  const t = messages.login;
  const tc = messages.common;

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      const session = await setupApi.login({
        username: username.trim(),
        password,
      });
      setAccessToken(session.accessToken);
      if (onAuthenticated) {
        onAuthenticated();
      } else {
        window.location.assign('/');
      }
    } catch (err) {
      if (err instanceof ApiClientError && err.status === 401) {
        setError(t.invalidCredentials);
      } else {
        setError(err instanceof Error ? err.message : t.invalidCredentials);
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
          <strong>{authConfig?.organizationName || tc.appTitle}</strong>
          <span className="ash-badge ash-badge-ok">{t.localAuthBadge}</span>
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

      <main className="auth-card auth-card-narrow" data-testid="login-card">
        <h1>{t.pageTitle}</h1>
        <p className="muted">{t.pageSubtitle}</p>

        {error && (
          <div className="error-banner" role="alert" data-testid="login-error-banner">
            {error}
          </div>
        )}

        <form className="auth-form" onSubmit={handleSubmit} data-testid="login-form">
          <label className="form-field">
            <span>{t.usernameLabel}</span>
            <input
              type="text"
              required
              autoComplete="username"
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              data-testid="login-username"
            />
          </label>

          <label className="form-field">
            <span>{t.passwordLabel}</span>
            <input
              type="password"
              required
              autoComplete="current-password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              data-testid="login-password"
            />
          </label>

          <button type="submit" className="btn-primary" disabled={submitting} data-testid="login-submit-btn">
            {submitting ? t.signingInBtn : t.signInBtn}
          </button>
        </form>

        {authConfig?.oidcConfigured && (
          <p className="muted" style={{ marginTop: 14, fontSize: 12 }}>
            {t.oidcHint}
          </p>
        )}
      </main>
    </div>
  );
}
