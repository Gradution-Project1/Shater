using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Module.User.Application.Common.Abstractions;

namespace Shater.API.E2ETests.Infrastructure;

public sealed record SentEmail(
    string ToEmail,
    string Subject,
    string HtmlBody,
    DateTime SentAt);

public sealed partial class TestEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<SentEmail> _sentEmails = new();

    public IReadOnlyList<SentEmail> SentEmails => _sentEmails.ToArray();

    public Task SendAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        _sentEmails.Enqueue(new SentEmail(toEmail, subject, htmlBody, DateTime.UtcNow));
        return Task.CompletedTask;
    }

    public string GetLatestOtp(string toEmail)
    {
        var email = _sentEmails
            .Where(x => string.Equals(x.ToEmail, toEmail, StringComparison.OrdinalIgnoreCase))
            .LastOrDefault()
            ?? throw new InvalidOperationException($"No email was sent to {toEmail}.");

        var match = SixDigitOtpRegex().Match(email.HtmlBody);

        if (!match.Success)
        {
            throw new InvalidOperationException(
                $"Could not find a 6-digit OTP in email body sent to {toEmail}.");
        }

        return match.Groups[1].Value;
    }

    [GeneratedRegex(@">(\d{6})<")]
    private static partial Regex SixDigitOtpRegex();
}
