using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Module.User.Application.Common.Abstractions;
using Module.User.Infrastructure.Persistence;

namespace Shater.API.E2ETests.Infrastructure;

public sealed class ShaterWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;
    private readonly Dictionary<string, string?> _configOverrides;

    public TestEmailSender EmailSender { get; } = new();

    public ShaterWebApplicationFactory(Dictionary<string, string?>? configOverrides = null)
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _configOverrides = configOverrides ?? new Dictionary<string, string?>();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "Shater.Test.API",
            ["Jwt:Audience"] = "Shater.Test.Client",
            ["Jwt:SecretKey"] = "Shater_E2E_Test_Signing_Key_At_Least_32_Bytes_Long_2026!",
            ["Jwt:AccessTokenMinutes"] = "15",
            ["Jwt:RefreshTokenDays"] = "7",
            ["PasswordReset:OtpExpirationMinutes"] = "15",
            ["PasswordReset:ResetSessionExpirationMinutes"] = "15",
            ["PasswordReset:MaxVerificationAttempts"] = "3",
            ["PasswordReset:ResendCooldownSeconds"] = "0",
            ["EmailSettings:VerificationCodeMinutes"] = "15",
            ["RateLimiting:PasswordResetEmail:PermitLimit"] = "3",
            ["RateLimiting:PasswordResetEmail:WindowMinutes"] = "15",
            ["RateLimiting:VerificationEmail:PermitLimit"] = "3",
            ["RateLimiting:VerificationEmail:WindowMinutes"] = "15",
            ["RateLimiting:OtpVerification:PermitLimit"] = "10",
            ["RateLimiting:OtpVerification:WindowMinutes"] = "15"
        };

        foreach (var (key, value) in _configOverrides)
        {
            settings[key] = value;
        }

        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();

            services.RemoveAll<DbContextOptions<UserDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<UserDbContext>>();
            services.RemoveAll<UserDbContext>();

            services.AddDbContext<UserDbContext>(options =>
                options.UseSqlite(_connection));

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(EmailSender);

            using var scope = services.BuildServiceProvider().CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<UserDbContext>();
            dbContext.Database.EnsureCreated();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
