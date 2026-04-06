namespace MaintenanceAutomation.Infrastructure.Config;

public class EmailSettings
{
    public bool Enabled { get; set; } = true;
    public string From { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "Maintenance Service";
    public string SmtpHost { get; set; } = "smtp.gmail.com";
    public int SmtpPort { get; set; } = 587;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool UseSSL { get; set; } = true;
}
