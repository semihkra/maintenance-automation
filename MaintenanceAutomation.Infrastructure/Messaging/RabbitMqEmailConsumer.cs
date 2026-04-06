using System.Text;
using System.Text.Json;
using MaintenanceAutomation.Application.Interfaces.Services;
using MaintenanceAutomation.Infrastructure.Config;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MaintenanceAutomation.Infrastructure.Messaging;

public sealed class RabbitMqEmailConsumer : BackgroundService, IDisposable
{
    private readonly ILogger<RabbitMqEmailConsumer> _logger;
    private readonly IEmailSender _emailSender;
    private readonly EmailSettings _emailSettings;
    private readonly string _host;
    private readonly int _port;
    private readonly string _user;
    private readonly string _pass;
    private readonly string _queueName;

    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqEmailConsumer(
        IConfiguration config,
        IEmailSender emailSender,
        IOptions<EmailSettings> emailSettings,
        ILogger<RabbitMqEmailConsumer> logger)
    {
        _emailSender = emailSender;
        _emailSettings = emailSettings.Value;
        _logger = logger;

        var section = config.GetSection("RabbitMq");
        _host      = section["Host"] ?? "localhost";
        _port      = int.TryParse(section["Port"], out var p) ? p : 5672;
        _user      = section["User"] ?? "guest";
        _pass      = section["Pass"] ?? "guest";
        _queueName = section["QueueName"] ?? "maintenance.email";
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(3000, stoppingToken);

        const int maxRetries = 10;
        const int retryDelayMs = 3000;

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                await InitializeAsync(stoppingToken);
                _logger.LogInformation("✅ RabbitMQ Email Consumer başlatıldı — queue: {Queue}", _queueName);
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "RabbitMQ Consumer bağlantı denemesi {Attempt}/{Max} başarısız: {Msg}",
                    attempt, maxRetries, ex.Message);

                if (attempt == maxRetries)
                {
                    _logger.LogError("⚠️ RabbitMQ Consumer başlatılamadı! Email consuming devre dışı.");
                    return;
                }

                await Task.Delay(retryDelayMs, stoppingToken);
            }
        }

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) {  }
    }

    private async Task InitializeAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = _host,
            Port = _port,
            UserName = _user,
            Password = _pass
        };

        _connection = await factory.CreateConnectionAsync(ct);
        _channel = await _connection.CreateChannelAsync(cancellationToken: ct);

        await _channel.QueueDeclareAsync(
            queue: _queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: ct);

        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: ct);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += OnMessageReceivedAsync;

        await _channel.BasicConsumeAsync(
            queue: _queueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: ct);
    }

    private async Task OnMessageReceivedAsync(object sender, BasicDeliverEventArgs ea)
    {
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            var msg = JsonSerializer.Deserialize<EmailQueueMessage>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (msg == null || string.IsNullOrWhiteSpace(msg.To))
            {
                _logger.LogWarning("Geçersiz email mesajı alındı, atlanıyor.");
                await AckAsync(ea);
                return;
            }

            if (!_emailSettings.Enabled)
            {
                _logger.LogDebug("Email devre dışı — mesaj ACK edilip atlanıyor. To: {To}", msg.To);
                await AckAsync(ea);
                return;
            }

            var htmlBody = BuildHtmlBody();

            await _emailSender.SendAsync(msg.To, "Cihaz Bakım Hatırlatması", htmlBody);

            _logger.LogInformation("📧 Email gönderildi: {To}", msg.To);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Email gönderimi başarısız — mesaj ACK edilip atlanıyor.");
        }

        await AckAsync(ea);
    }

    private async Task AckAsync(BasicDeliverEventArgs ea)
    {
        try
        {
            if (_channel is { IsOpen: true })
                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ACK gönderilemedi.");
        }
    }

    private static string BuildHtmlBody()
    {
        return """
        <!DOCTYPE html>
        <html>
        <head><meta charset="utf-8"></head>
        <body style="font-family: 'Segoe UI', Arial, sans-serif; color: #333; line-height: 1.6; max-width: 600px; margin: 0 auto; padding: 20px;">
          <div style="background: linear-gradient(135deg, #0066cc, #004499); padding: 20px 30px; border-radius: 8px 8px 0 0;">
            <h2 style="color: #fff; margin: 0;">🔧 Bakım Hatırlatması</h2>
          </div>
          <div style="background: #f9f9f9; padding: 25px 30px; border: 1px solid #e0e0e0; border-top: none;">
            <p>Merhaba,</p>
            <p>Sistemimizde kayıtlı olan cihazınız için planlanan bakım tarihi yaklaşmaktadır.</p>
            <p>Cihazınızın sağlıklı çalışmaya devam edebilmesi için bakım işleminin planlanan tarihten önce yapılması önerilir.</p>
            <p>Bakım randevusu veya detaylı bilgi için servis ekibimiz ile iletişime geçebilirsiniz.</p>
            <br />
            <p>Saygılarımızla,<br /><strong>Teknik Servis Ekibi</strong></p>
          </div>
          <div style="background: #e8e8e8; padding: 12px 30px; border-radius: 0 0 8px 8px; text-align: center; font-size: 11px; color: #888;">
            This email was generated automatically by the Maintenance Automation System.
          </div>
        </body>
        </html>
        """;
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }

    private sealed class EmailQueueMessage
    {
        public string To { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string SentAtUtc { get; set; } = string.Empty;
    }
}
