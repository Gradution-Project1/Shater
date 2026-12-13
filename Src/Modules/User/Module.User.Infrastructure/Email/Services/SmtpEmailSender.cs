using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Module.User.Application.Common.Abstractions;
using Module.User.Infrastructure.Email.Settings;

namespace Module.User.Infrastructure.Email.Services;

public class SmtpEmailSender : IEmailSender
{
    private const int DefaultTimeoutMilliseconds = 15_000;

    private readonly EmailSettings _settings;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(
        IOptions<EmailSettings> options,
        ILogger<SmtpEmailSender> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        var missingSettings = new List<string>();

        if (string.IsNullOrWhiteSpace(_settings.SmtpServer))
        {
            missingSettings.Add($"{EmailSettings.SectionName}:SmtpServer");
        }

        if (string.IsNullOrWhiteSpace(_settings.Username))
        {
            missingSettings.Add($"{EmailSettings.SectionName}:Username");
        }

        if (string.IsNullOrWhiteSpace(_settings.Password))
        {
            missingSettings.Add($"{EmailSettings.SectionName}:Password");
        }

        if (missingSettings.Count > 0)
        {
            var messageText =
                $"SMTP email delivery is not configured. Missing setting(s): {string.Join(", ", missingSettings)}.";

            _logger.LogError(
                "Cannot send email to {ToEmail} with subject '{Subject}': {Error}",
                toEmail,
                subject,
                messageText);

            throw new InvalidOperationException(messageText);
        }

        var senderEmail = string.IsNullOrWhiteSpace(_settings.SenderEmail)
            ? _settings.Username
            : _settings.SenderEmail;

        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(_settings.SenderName, senderEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;

        message.Body = new BodyBuilder
        {
            HtmlBody = htmlBody
        }.ToMessageBody();

        using var client = new SmtpClient
        {
            Timeout = DefaultTimeoutMilliseconds,
            CheckCertificateRevocation = false
        };

        var socketOptions = _settings.SmtpPort switch
        {
            465 => SecureSocketOptions.SslOnConnect,
            587 => SecureSocketOptions.StartTls,
            _ => SecureSocketOptions.Auto
        };

        try
        {
            await client.ConnectAsync(
                _settings.SmtpServer,
                _settings.SmtpPort,
                socketOptions,
                cancellationToken);

            await client.AuthenticateAsync(
                _settings.Username,
                _settings.Password,
                cancellationToken);

            await MailKit.IMailTransportExtensions.SendAsync(
                client,
                message,
                cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation(
                "Email with subject '{Subject}' successfully sent to {ToEmail} via {SmtpServer}:{SmtpPort}.",
                subject,
                toEmail,
                _settings.SmtpServer,
                _settings.SmtpPort);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to send email with subject '{Subject}' to {ToEmail} via {SmtpServer}:{SmtpPort}.",
                subject,
                toEmail,
                _settings.SmtpServer,
                _settings.SmtpPort);

            throw;
        }
    }
}
