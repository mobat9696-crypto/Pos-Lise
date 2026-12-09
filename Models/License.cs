namespace LicenseServer.Models;

public class License
{
    public int Id { get; set; }
    public string LicenseKey { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Type { get; set; } = "Trial";
    public int MaxComputers { get; set; } = 1;
    public DateTime CreatedDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public bool IsRevoked { get; set; } = false;
    public bool CloudEnabled { get; set; } = false;
    public bool EmailEnabled { get; set; } = false;
    public bool SmsEnabled { get; set; } = false;
}

public class Activation
{
    public int Id { get; set; }
    public int LicenseId { get; set; }
    public string HardwareId { get; set; } = string.Empty;
    public string? ComputerName { get; set; }
    public string? IpAddress { get; set; }
    public DateTime ActivatedAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ValidationLog
{
    public int Id { get; set; }
    public string LicenseKey { get; set; } = string.Empty;
    public string? HardwareId { get; set; }
    public string Action { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? IpAddress { get; set; }
    public DateTime Timestamp { get; set; }
}
