# Security notes

## CodeQL rules excluded after review

- **cs/web/missing-token-validation** - `IntegrityEventsController` and `AssessmentSessionInfoController` are called by the Electron agent with a session-scoped bearer token (HP-025). There is no cookie or ambient browser credential, so CSRF does not apply. They carry `[IgnoreAntiforgeryToken]` deliberately. Every cookie-authenticated endpoint is still covered by the global `AutoValidateAntiforgeryTokenAttribute` in `Program.cs`.
- **cs/sensitive-data-transmission** - the only finding was `SmtpEmailSender`, the local Mailpit sender (STUB HP-004). It uses TLS for any non-loopback host. Production mail goes through `BrevoEmailSender` over HTTPS.
