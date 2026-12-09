using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Module.User.Application.Common.Abstractions;
using Module.User.Infrastructure.Email.Settings;

namespace Module.User.Infrastructure.Email.Services;

public class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(
        IOptions<EmailSettings> options,
        IHostEnvironment environment,
        ILogger<SmtpEmailSender> logger)
    {
        _settings = options.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task SendAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.SmtpServer) ||
            string.IsNullOrWhiteSpace(_settings.Username) ||
            string.IsNullOrWhiteSpace(_settings.Password))
        {
            // Local development often runs without an SMTP account. Log the
            // message instead of sending it so the OTP flow stays testable.
            if (_environment.IsDevelopment())
            {
                _logger.LogWarning(
                    "SMTP is not configured; email to {ToEmail} with subject '{Subject}' was not sent. Body: {Body}",
                    toEmail,
                    subject,
                    htmlBody);

                return;
            }

            throw new InvalidOperationException(
                "EmailSettings (SmtpServer, Username, Password) are not configured.");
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
            CheckCertificateRevocation = false
        };

        var socketOptions = _settings.SmtpPort == 465
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;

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
    }
}
