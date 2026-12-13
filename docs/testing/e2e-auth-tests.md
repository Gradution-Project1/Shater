# Auth, OTP & Rate Limiting — E2E Test Guide

This document describes the End-to-End (E2E) test suite for the `Shater.API` authentication, OTP verification, password reset, and rate limiting flows.

## Test Project Location

```text
Tests/Shater.API.E2ETests/
├── Shater.API.E2ETests.csproj
├── AuthAndOtpE2ETests.cs
└── Infrastructure/
    ├── ShaterWebApplicationFactory.cs
    └── TestEmailSender.cs
```

## How the Test Harness Works

- **Full HTTP Pipeline:** Uses `WebApplicationFactory<Program>` (`Microsoft.AspNetCore.Mvc.Testing`) to boot the real `Shater.API` middleware pipeline (ForwardedHeaders, CORS, RateLimiter, JWT Auth, Controllers, Model Validation, and `ProblemDetails` responses).
- **Isolated Database:** Each test runs against its own in-memory SQLite relational database (`Microsoft.EntityFrameworkCore.Sqlite`), supporting real `Serializable` transactions used by token refresh and password reset — no SQL Server/LocalDB instance is required.
- **In-Memory Email Capture:** `TestEmailSender` replaces `IEmailSender` to capture every dispatched HTML email and extract the 6-digit OTP code without requiring SMTP credentials.
- **Ephemeral Data Protection:** Uses `UseEphemeralDataProtectionProvider()` so ASP.NET Core Identity token generation does not touch the host machine's key ring.
- **Per-IP Rate Limit Testing:** Sends distinct `X-Forwarded-For` headers per test to verify both `UseForwardedHeaders()` and per-IP rate limit partitioning cleanly.

## Covered E2E Test Cases

| # | Test Name | Flow / Endpoints Covered | Key Assertions |
| :--- | :--- | :--- | :--- |
| 1 | `Register_VerifyEmailOtp_Login_Refresh_AndLogout_EndToEndSucceeds` | `POST /api/auth/register`, `/login`, `/verify-email`, `/refresh`, `/logout` | `201` on register; `403 Auth.EmailNotVerified` before verification; `400` on wrong OTP; `200` + JWT/refresh token on valid OTP; refresh rotates token; `204` on logout; `401` on revoked refresh token. |
| 2 | `ResendVerificationOtp_InvalidatesPreviousOtp_AndSucceedsWithNewOtp` | `POST /api/auth/register`, `/resend-verification-otp`, `/verify-email` | Resending invalidates the previous OTP (`400`) and succeeds (`200`) with the latest OTP. |
| 3 | `ForgotPassword_VerifyOtp_ResetPassword_RevokesOldSessions_AndUpdatesPassword` | `POST /api/auth/forgot-password`, `/verify-password-reset-otp`, `/reset-password`, `/refresh`, `/login` | Issues 6-digit reset OTP; exchanges OTP for single-use `ResetSessionToken`; resets password (`200`); revokes prior refresh sessions (`401`); rejects token reuse (`400`); old password fails (`401`) and new password succeeds (`200`). |
| 4 | `VerifyPasswordResetOtp_LocksOutAfterMaxFailedAttempts` | `POST /api/auth/forgot-password`, `/verify-password-reset-otp` | Rejects wrong OTPs (`400`); locks out on max attempt (`429 Auth.TooManyPasswordResetAttempts`); invalidates the token even if the real OTP is submitted afterward. |
| 5 | `ResendPasswordReset_EnforcesPerUserCooldown` | `POST /api/auth/forgot-password`, `/resend-password-reset` | Immediate resend within `ResendCooldownSeconds` returns `429 Auth.PasswordResetCooldown`. |
| 6 | `PasswordResetEmailEndpoints_EnforceRateLimit_AndPartitionByClientIp` | `POST /api/auth/forgot-password`, `/resend-password-reset` | 4th request within window from same IP returns `429` `application/problem+json` (`RateLimit.TooManyRequests`) with `Retry-After` header; a different IP succeeds (`200`). |
| 7 | `VerificationEmailEndpoints_EnforceRateLimit_Returning429ProblemDetails` | `POST /api/auth/resend-verification-otp` | 4th request within window returns `429` `ProblemDetails` + `Retry-After` header. |
| 8 | `OtpVerificationEndpoints_EnforceRateLimit_Returning429ProblemDetails` | `POST /api/auth/verify-email`, `/verify-password-reset-otp` | Enforces configured `OtpVerification` permit limit across OTP verification endpoints (`429` + `Retry-After`). |

## How to Run

Run all tests from the repository root:

```powershell
dotnet test
```

Or run only the E2E test project:

```powershell
dotnet test Tests\Shater.API.E2ETests\Shater.API.E2ETests.csproj
```

> **Tip:** If `Shater.API` is currently running in `Debug` mode (locking `Src/Shater.API/bin/Debug`), either stop the running API or run tests in `Release`:
> ```powershell
> dotnet test Tests\Shater.API.E2ETests\Shater.API.E2ETests.csproj -c Release
> ```

## Latest Verified Run

- **Status:** Passed
- **Total:** 8
- **Passed:** 8
- **Failed:** 0
- **Skipped:** 0
- **Duration:** ~6s
