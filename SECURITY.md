# Security Policy

## OAuth Credentials & Local Configuration

- **TypeStrike** uses Desktop OAuth 2.0 with PKCE (`GoogleAuthManager.cs`) on a local loopback socket (`127.0.0.1`).
- Real Google OAuth credentials (`Assets/StreamingAssets/google_oauth.json`) are strictly **gitignored** and must **never** be committed to the repository or bundled into public release archives.
- Only the placeholder template [`Assets/StreamingAssets/google_oauth.example.json`](Assets/StreamingAssets/google_oauth.example.json) is tracked in version control.

## Reporting a Vulnerability

If you discover a security issue (such as an authentication flaw or accidental secret exposure):

1. Please **do not** open a public issue containing sensitive details or credentials.
2. Report it privately through GitHub's **Security Advisories** tab on this repository (or contact the repository maintainer directly).
3. We will review and address valid reports promptly.
