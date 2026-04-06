using System.Net;
using System.Net.Mail;
using MaintenanceAutomation.Application.Interfaces.Services;
using MaintenanceAutomation.Infrastructure.Config;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MaintenanceAutomation.Infrastructure.Services;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<EmailSettings> settings, ILogger<SmtpEmailSender> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string body)
    {
        if (!_settings.Enabled)
        {
            _logger.LogDebug("Email sending is disabled. Skipping email to {To}.", to);
            return;
        }

        if (string.IsNullOrWhiteSpace(_settings.User) || string.IsNullOrWhiteSpace(_settings.Password))
        {
            _logger.LogWarning("SMTP credentials are missing. Cannot send email to {To}.", to);
            return;
        }

        using var message = new MailMessage();
        message.From = new MailAddress(_settings.From, _settings.DisplayName);
        message.To.Add(new MailAddress(to));
        message.Subject = subject;
        message.Body = body;
        message.IsBodyHtml = true;

        using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort);
        client.Credentials = new NetworkCredential(_settings.User, _settings.Password);
        client.EnableSsl = _settings.UseSSL;
        client.DeliveryMethod = SmtpDeliveryMethod.Network;

        try
        {
            await client.SendMailAsync(message);
            _logger.LogInformation("✅ Email sent to {To} — Subject: {Subject}", to, subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to send email to {To}", to);
            throw;
        }
    }
}
