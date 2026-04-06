using System.Text;
using System.Text.Json;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace MaintenanceAutomation.Infrastructure.Services;

public sealed class RabbitMqEmailNotificationSender : INotificationSender, IDisposable
{
    private readonly ILogger<RabbitMqEmailNotificationSender> _logger;
    private readonly string _hostName;
    private readonly int _port;
    private readonly string _userName;
    private readonly string _password;
    private readonly string _queueName;

    private IConnection? _connection;
    private IChannel? _channel;
    private bool _disposed;

    public RabbitMqEmailNotificationSender(
        IConfiguration config,
        ILogger<RabbitMqEmailNotificationSender> logger)
    {
        _logger = logger;
        var section = config.GetSection("RabbitMq");
        _hostName  = section["Host"] ?? "localhost";
        _port      = int.TryParse(section["Port"], out var p) ? p : 5672;
        _userName  = section["User"] ?? "guest";
        _password  = section["Pass"] ?? "guest";
        _queueName = section["QueueName"] ?? "maintenance.email";
    }

    public async Task SendAsync(
        string recipient,
        string subject,
        string body,
        NotificationType type,
        CancellationToken cancellationToken = default)
    {
        if (type != NotificationType.Email)
            return;

        try
        {
            await EnsureConnectionAsync(cancellationToken);

            var message = new
            {
                to = recipient,
                subject,
                body,
                sentAtUtc = DateTime.UtcNow.ToString("o")
            };

            var json = JsonSerializer.Serialize(message);
            var bytes = Encoding.UTF8.GetBytes(json);

            var props = new BasicProperties
            {
                DeliveryMode = DeliveryModes.Persistent,
                ContentType = "application/json"
            };

            await _channel!.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: _queueName,
                mandatory: false,
                basicProperties: props,
                body: bytes,
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "[RabbitMQ] Published email notification to queue '{Queue}' for {Recipient}",
                _queueName, recipient);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to publish email notification to RabbitMQ for {Recipient}", recipient);
            throw;
        }
    }

    private async Task EnsureConnectionAsync(CancellationToken ct)
    {
        if (_connection is { IsOpen: true } && _channel is { IsOpen: true })
            return;

        var factory = new ConnectionFactory
        {
            HostName = _hostName,
            Port = _port,
            UserName = _userName,
            Password = _password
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
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
