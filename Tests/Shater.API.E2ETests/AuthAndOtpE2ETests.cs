using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Module.User.Application.Common.Errors;
using Module.User.Application.Features.Authentication.Contracts;
using Shater.API.E2ETests.Infrastructure;

namespace Shater.API.E2ETests;

public sealed class AuthAndOtpE2ETests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public async Task Register_VerifyEmailOtp_Login_Refresh_AndLogout_EndToEndSucceeds()
    {
        using var factory = new ShaterWebApplicationFactory();
        using var client = CreateClientWithIp(factory, "10.0.1.1");

        const string email = "parent.one@shater.test";
        const string password = "Password123!";

        // 1. Register
        var registerResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest
            {
                FirstName = "Sara",
                LastName = "Ali",
                Email = email,
                Password = password,
                ConfirmPassword = password
            });

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var registerBody = await registerResponse.Content.ReadFromJsonAsync<RegisterResponse>(JsonOptions);
        Assert.NotNull(registerBody);
        Assert.True(registerBody.RequiresEmailVerification);
        Assert.Equal(email, registerBody.Email);

        var otp = factory.EmailSender.GetLatestOtp(email);
        Assert.Equal(6, otp.Length);

        // 2. Login before email verification should fail with 403 EmailNotVerified
        var unverifiedLoginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.Forbidden, unverifiedLoginResponse.StatusCode);
        var unverifiedProblem = await unverifiedLoginResponse.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.Equal(AuthErrors.EmailNotVerifiedCode, unverifiedProblem?.Title);

        // 3. Wrong OTP fails with 400
        var wrongOtpResponse = await client.PostAsJsonAsync(
            "/api/auth/verify-email",
            new VerifyEmailRequest { Email = email, Otp = otp == "000000" ? "111111" : "000000" });

        Assert.Equal(HttpStatusCode.BadRequest, wrongOtpResponse.StatusCode);
        var wrongOtpProblem = await wrongOtpResponse.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.Equal(AuthErrors.InvalidVerificationCodeCode, wrongOtpProblem?.Title);

        // 4. Correct OTP verifies email and issues tokens
        var verifyResponse = await client.PostAsJsonAsync(
            "/api/auth/verify-email",
            new VerifyEmailRequest { Email = email, Otp = otp });

        Assert.Equal(HttpStatusCode.OK, verifyResponse.StatusCode);
        var verifiedAuth = await verifyResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(verifiedAuth);
        Assert.False(string.IsNullOrWhiteSpace(verifiedAuth.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(verifiedAuth.RefreshToken));

        // 5. Login now succeeds
        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginAuth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(loginAuth);

        // 6. Refresh rotates the refresh token
        var refreshResponse = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequest { RefreshToken = loginAuth.RefreshToken });

        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        var refreshedAuth = await refreshResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(refreshedAuth);
        Assert.NotEqual(loginAuth.RefreshToken, refreshedAuth.RefreshToken);

        // 7. Logout revokes the active session
        var logoutResponse = await client.PostAsJsonAsync(
            "/api/auth/logout",
            new RefreshTokenRequest { RefreshToken = refreshedAuth.RefreshToken });

        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        // 8. Refreshing with the logged-out token fails with 401
        var refreshAfterLogout = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequest { RefreshToken = refreshedAuth.RefreshToken });

        Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterLogout.StatusCode);
    }

    [Fact]
    public async Task ResendVerificationOtp_InvalidatesPreviousOtp_AndSucceedsWithNewOtp()
    {
        using var factory = new ShaterWebApplicationFactory();
        using var client = CreateClientWithIp(factory, "10.0.1.2");

        const string email = "resend.verify@shater.test";
        const string password = "Password123!";

        var registerResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest
            {
                FirstName = "Omar",
                LastName = "Hassan",
                Email = email,
                Password = password,
                ConfirmPassword = password
            });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var firstOtp = factory.EmailSender.GetLatestOtp(email);

        var resendResponse = await client.PostAsJsonAsync(
            "/api/auth/resend-verification-otp",
            new ResendVerificationOtpRequest { Email = email });
        Assert.Equal(HttpStatusCode.OK, resendResponse.StatusCode);

        var secondOtp = factory.EmailSender.GetLatestOtp(email);

        if (firstOtp != secondOtp)
        {
            var oldOtpResponse = await client.PostAsJsonAsync(
                "/api/auth/verify-email",
                new VerifyEmailRequest { Email = email, Otp = firstOtp });
            Assert.Equal(HttpStatusCode.BadRequest, oldOtpResponse.StatusCode);
        }

        var verifyWithLatestResponse = await client.PostAsJsonAsync(
            "/api/auth/verify-email",
            new VerifyEmailRequest { Email = email, Otp = secondOtp });

        Assert.Equal(HttpStatusCode.OK, verifyWithLatestResponse.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_VerifyOtp_ResetPassword_RevokesOldSessions_AndUpdatesPassword()
    {
        using var factory = new ShaterWebApplicationFactory();
        using var client = CreateClientWithIp(factory, "10.0.2.1");

        const string email = "reset.flow@shater.test";
        const string oldPassword = "OldPassword123!";
        const string newPassword = "NewPassword456!";

        var initialAuth = await RegisterAndVerifyUserAsync(client, factory, email, oldPassword);

        // 1. Request password reset OTP
        var forgotResponse = await client.PostAsJsonAsync(
            "/api/auth/forgot-password",
            new ForgotPasswordRequest { Email = email });
        Assert.Equal(HttpStatusCode.OK, forgotResponse.StatusCode);

        var resetOtp = factory.EmailSender.GetLatestOtp(email);

        // 2. Verify OTP and obtain single-use reset session token
        var verifyOtpResponse = await client.PostAsJsonAsync(
            "/api/auth/verify-password-reset-otp",
            new VerifyPasswordResetOtpRequest { Email = email, Otp = resetOtp });
        Assert.Equal(HttpStatusCode.OK, verifyOtpResponse.StatusCode);

        var verifyOtpBody = await verifyOtpResponse.Content
            .ReadFromJsonAsync<VerifyPasswordResetOtpResponse>(JsonOptions);
        Assert.NotNull(verifyOtpBody);
        Assert.False(string.IsNullOrWhiteSpace(verifyOtpBody.ResetSessionToken));
        Assert.True(verifyOtpBody.ExpiresAt > DateTime.UtcNow);

        // 3. Reset password using reset session token
        var resetResponse = await client.PostAsJsonAsync(
            "/api/auth/reset-password",
            new ResetPasswordRequest
            {
                Email = email,
                ResetSessionToken = verifyOtpBody.ResetSessionToken,
                NewPassword = newPassword,
                ConfirmPassword = newPassword
            });
        Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);

        // 4. Existing refresh session must be revoked
        var oldSessionRefresh = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequest { RefreshToken = initialAuth.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, oldSessionRefresh.StatusCode);

        // 5. Reusing the same reset session token must fail
        var reuseSessionResponse = await client.PostAsJsonAsync(
            "/api/auth/reset-password",
            new ResetPasswordRequest
            {
                Email = email,
                ResetSessionToken = verifyOtpBody.ResetSessionToken,
                NewPassword = "AnotherPassword789!",
                ConfirmPassword = "AnotherPassword789!"
            });
        Assert.Equal(HttpStatusCode.BadRequest, reuseSessionResponse.StatusCode);
        var reuseProblem = await reuseSessionResponse.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.Equal(AuthErrors.InvalidPasswordResetSessionCode, reuseProblem?.Title);

        // 6. Old password fails, new password succeeds
        var oldLoginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Email = email, Password = oldPassword });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLoginResponse.StatusCode);

        var newLoginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Email = email, Password = newPassword });
        Assert.Equal(HttpStatusCode.OK, newLoginResponse.StatusCode);
    }

    [Fact]
    public async Task VerifyPasswordResetOtp_LocksOutAfterMaxFailedAttempts()
    {
        using var factory = new ShaterWebApplicationFactory(new Dictionary<string, string?>
        {
            ["PasswordReset:MaxVerificationAttempts"] = "3"
        });
        using var client = CreateClientWithIp(factory, "10.0.2.2");

        const string email = "lockout.reset@shater.test";
        await RegisterAndVerifyUserAsync(client, factory, email, "Password123!");

        var forgotResponse = await client.PostAsJsonAsync(
            "/api/auth/forgot-password",
            new ForgotPasswordRequest { Email = email });
        Assert.Equal(HttpStatusCode.OK, forgotResponse.StatusCode);

        var realOtp = factory.EmailSender.GetLatestOtp(email);
        var wrongOtp = realOtp == "111111" ? "222222" : "111111";

        // Attempts 1 & 2 -> 400 InvalidPasswordResetOtp
        for (var i = 0; i < 2; i++)
        {
            var attempt = await client.PostAsJsonAsync(
                "/api/auth/verify-password-reset-otp",
                new VerifyPasswordResetOtpRequest { Email = email, Otp = wrongOtp });
            Assert.Equal(HttpStatusCode.BadRequest, attempt.StatusCode);

            var problem = await attempt.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
            Assert.Equal(AuthErrors.InvalidPasswordResetOtpCode, problem?.Title);
        }

        // Attempt 3 -> 429 TooManyPasswordResetAttempts (token invalidated)
        var thirdAttempt = await client.PostAsJsonAsync(
            "/api/auth/verify-password-reset-otp",
            new VerifyPasswordResetOtpRequest { Email = email, Otp = wrongOtp });
        Assert.Equal(HttpStatusCode.TooManyRequests, thirdAttempt.StatusCode);

        var lockoutProblem = await thirdAttempt.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.Equal(AuthErrors.TooManyPasswordResetAttemptsCode, lockoutProblem?.Title);

        // Even the real OTP is now rejected because the token was marked used
        var realOtpAfterLockout = await client.PostAsJsonAsync(
            "/api/auth/verify-password-reset-otp",
            new VerifyPasswordResetOtpRequest { Email = email, Otp = realOtp });
        Assert.Equal(HttpStatusCode.BadRequest, realOtpAfterLockout.StatusCode);
    }

    [Fact]
    public async Task ResendPasswordReset_EnforcesPerUserCooldown()
    {
        using var factory = new ShaterWebApplicationFactory(new Dictionary<string, string?>
        {
            ["PasswordReset:ResendCooldownSeconds"] = "60"
        });
        using var client = CreateClientWithIp(factory, "10.0.2.3");

        const string email = "cooldown.reset@shater.test";
        await RegisterAndVerifyUserAsync(client, factory, email, "Password123!");

        var firstRequest = await client.PostAsJsonAsync(
            "/api/auth/forgot-password",
            new ForgotPasswordRequest { Email = email });
        Assert.Equal(HttpStatusCode.OK, firstRequest.StatusCode);

        var immediateResend = await client.PostAsJsonAsync(
            "/api/auth/resend-password-reset",
            new ResendPasswordResetRequest { Email = email });
        Assert.Equal(HttpStatusCode.TooManyRequests, immediateResend.StatusCode);

        var problem = await immediateResend.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.Equal(AuthErrors.PasswordResetCooldownCode, problem?.Title);
    }

    [Fact]
    public async Task PasswordResetEmailEndpoints_EnforceRateLimit_AndPartitionByClientIp()
    {
        using var factory = new ShaterWebApplicationFactory(new Dictionary<string, string?>
        {
            ["RateLimiting:PasswordResetEmail:PermitLimit"] = "3",
            ["RateLimiting:PasswordResetEmail:WindowMinutes"] = "15"
        });

        using var clientA = CreateClientWithIp(factory, "10.0.3.10");
        using var clientB = CreateClientWithIp(factory, "10.0.3.20");

        // 3 requests across forgot-password and resend-password-reset share the PasswordResetEmail bucket
        Assert.Equal(
            HttpStatusCode.OK,
            (await clientA.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest { Email = "a@shater.test" })).StatusCode);

        Assert.Equal(
            HttpStatusCode.OK,
            (await clientA.PostAsJsonAsync("/api/auth/resend-password-reset", new ResendPasswordResetRequest { Email = "a@shater.test" })).StatusCode);

        Assert.Equal(
            HttpStatusCode.OK,
            (await clientA.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest { Email = "b@shater.test" })).StatusCode);

        // 4th request from same IP -> 429 ProblemDetails + Retry-After header
        var rateLimitedResponse = await clientA.PostAsJsonAsync(
            "/api/auth/resend-password-reset",
            new ResendPasswordResetRequest { Email = "b@shater.test" });

        await AssertRateLimitedResponseAsync(rateLimitedResponse);

        // Different IP is unaffected
        var otherIpResponse = await clientB.PostAsJsonAsync(
            "/api/auth/forgot-password",
            new ForgotPasswordRequest { Email = "a@shater.test" });
        Assert.Equal(HttpStatusCode.OK, otherIpResponse.StatusCode);
    }

    [Fact]
    public async Task VerificationEmailEndpoints_EnforceRateLimit_Returning429ProblemDetails()
    {
        using var factory = new ShaterWebApplicationFactory(new Dictionary<string, string?>
        {
            ["RateLimiting:VerificationEmail:PermitLimit"] = "3",
            ["RateLimiting:VerificationEmail:WindowMinutes"] = "15"
        });
        using var client = CreateClientWithIp(factory, "10.0.3.30");

        for (var i = 0; i < 3; i++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/auth/resend-verification-otp",
                new ResendVerificationOtpRequest { Email = $"user{i}@shater.test" });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var fourthResponse = await client.PostAsJsonAsync(
            "/api/auth/resend-verification-otp",
            new ResendVerificationOtpRequest { Email = "user4@shater.test" });

        await AssertRateLimitedResponseAsync(fourthResponse);
    }

    [Fact]
    public async Task OtpVerificationEndpoints_EnforceRateLimit_Returning429ProblemDetails()
    {
        using var factory = new ShaterWebApplicationFactory(new Dictionary<string, string?>
        {
            ["RateLimiting:OtpVerification:PermitLimit"] = "3",
            ["RateLimiting:OtpVerification:WindowMinutes"] = "15"
        });
        using var client = CreateClientWithIp(factory, "10.0.3.40");

        for (var i = 0; i < 3; i++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/auth/verify-email",
                new VerifyEmailRequest { Email = "missing@shater.test", Otp = "123456" });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var fourthResponse = await client.PostAsJsonAsync(
            "/api/auth/verify-password-reset-otp",
            new VerifyPasswordResetOtpRequest { Email = "missing@shater.test", Otp = "123456" });

        await AssertRateLimitedResponseAsync(fourthResponse);
    }

    private static HttpClient CreateClientWithIp(ShaterWebApplicationFactory factory, string ipAddress)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", ipAddress);
        return client;
    }

    private static async Task<AuthResponse> RegisterAndVerifyUserAsync(
        HttpClient client,
        ShaterWebApplicationFactory factory,
        string email,
        string password)
    {
        var registerResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest
            {
                FirstName = "Test",
                LastName = "Parent",
                Email = email,
                Password = password,
                ConfirmPassword = password
            });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var otp = factory.EmailSender.GetLatestOtp(email);

        var verifyResponse = await client.PostAsJsonAsync(
            "/api/auth/verify-email",
            new VerifyEmailRequest { Email = email, Otp = otp });
        Assert.Equal(HttpStatusCode.OK, verifyResponse.StatusCode);

        var auth = await verifyResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(auth);
        return auth;
    }

    private static async Task AssertRateLimitedResponseAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.Contains("Retry-After"));

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(429, problem.Status);
        Assert.Equal("RateLimit.TooManyRequests", problem.Title);
    }
}
