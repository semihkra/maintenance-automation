using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using System.Diagnostics;
using System.ServiceProcess;

namespace MaintenanceAutomation.Infrastructure.Services;

public sealed class RabbitMqStartupService : IHostedService, IDisposable
{
    private readonly ILogger<RabbitMqStartupService> _logger;
    private readonly string _host;
    private readonly int _port;
    private readonly string _user;
    private readonly string _pass;
    private readonly string _queueName;

    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqStartupService(IConfiguration config, ILogger<RabbitMqStartupService> logger)
    {
        _logger = logger;
        var section = config.GetSection("RabbitMq");
        _host      = section["Host"] ?? "localhost";
        _port      = int.TryParse(section["Port"], out var p) ? p : 5672;
        _user      = section["User"] ?? "guest";
        _pass      = section["Pass"] ?? "guest";
        _queueName = section["QueueName"] ?? "maintenance.email";
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await EnsureWindowsServiceRunningAsync(cancellationToken);

        var factory = new ConnectionFactory
        {
            HostName = _host,
            Port = _port,
            UserName = _user,
            Password = _pass
        };

        const int maxRetries = 10;
        const int delayMs = 3000;

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                _logger.LogInformation(
                    "RabbitMQ bağlantısı deneniyor... ({Attempt}/{Max}) {Host}:{Port}",
                    attempt, maxRetries, _host, _port);

                _connection = await factory.CreateConnectionAsync(cancellationToken);
                _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

                await _channel.QueueDeclareAsync(
                    queue: _queueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: cancellationToken);

                _logger.LogInformation(
                    "✅ RabbitMQ hazır — queue '{Queue}' oluşturuldu/doğrulandı.", _queueName);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "RabbitMQ bağlantısı başarısız (deneme {Attempt}/{Max}): {Message}",
                    attempt, maxRetries, ex.Message);

                if (attempt == maxRetries)
                {
                    _logger.LogError(
                        "⚠️  RabbitMQ'ya bağlanılamadı! Bildirim gönderimi çalışmayacak. " +
                        "RabbitMQ servisinin çalıştığından emin olun.");
                    return;
                }

                await Task.Delay(delayMs, cancellationToken);
            }
        }
    }

    private async Task EnsureWindowsServiceRunningAsync(CancellationToken ct)
    {
        try
        {
            var services = ServiceController.GetServices();
            var rabbitSvc = services.FirstOrDefault(s =>
                s.ServiceName.StartsWith("RabbitMQ", StringComparison.OrdinalIgnoreCase));

            if (rabbitSvc == null)
            {
                _logger.LogWarning(
                    "Windows'ta 'RabbitMQ' servisi bulunamadı. " +
                    "Servisin kurulu olduğundan emin olun.");
                return;
            }

            rabbitSvc.Refresh();

            if (rabbitSvc.Status == ServiceControllerStatus.Running)
            {
                _logger.LogInformation("✅ RabbitMQ Windows servisi zaten çalışıyor ({Name}).", rabbitSvc.ServiceName);
                return;
            }

            _logger.LogInformation("RabbitMQ servisi durmuş, başlatılıyor... ({Name})", rabbitSvc.ServiceName);

            var psi = new ProcessStartInfo
            {
                FileName = "net",
                Arguments = $"start \"{rabbitSvc.ServiceName}\"",
                UseShellExecute = true,
                Verb = "runas",           
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            var proc = Process.Start(psi);
            if (proc != null)
            {
                await proc.WaitForExitAsync(ct);
                if (proc.ExitCode == 0)
                {
                    _logger.LogInformation("✅ RabbitMQ servisi başlatıldı.");
                    await Task.Delay(5000, ct);
                }
                else
                {
                    _logger.LogWarning(
                        "RabbitMQ servisi 'net start' ile başlatılamadı (exit code: {Code}). " +
                        "Yönetici olarak çalıştırmayı deneyin.", proc.ExitCode);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "RabbitMQ Windows servisi kontrol/başlatma sırasında hata oluştu. " +
                "Manuel olarak başlatmanız gerekebilir.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _channel?.Dispose();
        _connection?.Dispose();
        _logger.LogInformation("RabbitMQ startup service stopped.");
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
