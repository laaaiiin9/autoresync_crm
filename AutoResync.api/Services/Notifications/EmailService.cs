using System.Net;
using System.Net.Mail;

namespace AutoResync.api.Services.Notifications;

public sealed class EmailSendResult
{
    public bool Sent { get; set; }
    public bool SkippedNotConfigured { get; set; }
    public string? Error { get; set; }
}

public interface IEmailService
{
    bool IsConfigured { get; }
    Task<EmailSendResult> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default);
}

public sealed class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    private string SmtpHost => _config["EmailSettings:SmtpHost"] ?? string.Empty;
    private int SmtpPort => int.TryParse(_config["EmailSettings:SmtpPort"], out var p) ? p : 587;
    private string SenderEmail => _config["EmailSettings:SenderEmail"] ?? string.Empty;
    private string SenderName => _config["EmailSettings:SenderName"] ?? "AutoResync CRM";
    private string Username => _config["EmailSettings:Username"] ?? SenderEmail;
    private string Password => _config["EmailSettings:Password"] ?? string.Empty;
    private bool EnableSsl => !bool.TryParse(_config["EmailSettings:EnableSsl"], out var ssl) || ssl;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(SmtpHost) &&
        !string.IsNullOrWhiteSpace(SenderEmail) &&
        !string.IsNullOrWhiteSpace(Password) &&
        !Password.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase);

    public async Task<EmailSendResult> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(toEmail) || !toEmail.Contains('@'))
        {
            return new EmailSendResult { Sent = false, Error = "Recipient has no valid email address." };
        }

        if (!IsConfigured)
        {
            _logger.LogInformation("[Email] SMTP not configured; skipped email to {Recipient} ({Subject}).", toEmail, subject);
            return new EmailSendResult { Sent = false, SkippedNotConfigured = true, Error = "SMTP EmailSettings is not configured yet." };
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(SenderEmail, SenderName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(new MailAddress(toEmail.Trim()));

            using var client = new SmtpClient(SmtpHost, SmtpPort)
            {
                EnableSsl = EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(Username, Password),
                Timeout = 15000
            };

            await client.SendMailAsync(message, ct);
            return new EmailSendResult { Sent = true };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Email] Failed sending email to {Recipient}: {Message}", toEmail, ex.Message);
            return new EmailSendResult { Sent = false, Error = ex.Message };
        }
    }
}
