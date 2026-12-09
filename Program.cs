using LicenseServer.Data;
using LicenseServer.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Get port from environment (Render sets PORT)
var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Configure services
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseCors();

// Get configuration
var apiSecretKey = Environment.GetEnvironmentVariable("API_SECRET_KEY") ?? "CHANGE-THIS-TO-RANDOM-STRING-123456789";
var dbPath = Environment.GetEnvironmentVariable("DATABASE_PATH") ?? "licenses.db";

// Ensure directory exists for database
var dbDirectory = Path.GetDirectoryName(dbPath);
if (!string.IsNullOrEmpty(dbDirectory) && !Directory.Exists(dbDirectory))
{
    Directory.CreateDirectory(dbDirectory);
}

var repository = new LicenseRepository($"Data Source={dbPath}");

// Middleware to verify API key
bool VerifyApiKey(HttpContext context)
{
    return context.Request.Headers.TryGetValue("X-API-Key", out var values) && values.FirstOrDefault() == apiSecretKey;
}

string GetIpAddress(HttpContext context)
{
    return context.Request.Headers.TryGetValue("X-Forwarded-For", out var values) 
        ? values.FirstOrDefault()?.Split(',')[0] ?? "unknown"
        : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}

// Health check endpoint
app.MapGet("/", () => Results.Json(new 
{ 
    status = "OK", 
    service = "Modern POS License Server", 
    version = "1.0",
    timestamp = DateTime.UtcNow
}));

app.MapGet("/health", () => Results.Json(new { status = "healthy" }));

// Activate License
app.MapPost("/api/license/activate", async (HttpContext context) =>
{
    try
    {
        if (!VerifyApiKey(context))
        {
            return Results.Json(new { success = false, message = "Invalid API key" }, statusCode: 401);
        }

        var body = await new StreamReader(context.Request.Body).ReadToEndAsync();
        var request = JsonSerializer.Deserialize<ActivationRequest>(body, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (request == null || string.IsNullOrWhiteSpace(request.LicenseKey) || string.IsNullOrWhiteSpace(request.HardwareId))
        {
            return Results.Json(new { success = false, message = "LicenseKey and HardwareId are required" }, statusCode: 400);
        }

        // Get license from database
        var license = await repository.GetLicenseByKeyAsync(request.LicenseKey);
        if (license == null)
        {
            await repository.LogValidationAsync(new ValidationLog
            {
                LicenseKey = request.LicenseKey,
                HardwareId = request.HardwareId,
                Action = "activate",
                Success = false,
                Message = "License not found",
                IpAddress = GetIpAddress(context),
                Timestamp = DateTime.UtcNow
            });
            return Results.Json(new { success = false, message = "License key not found" }, statusCode: 404);
        }

        // Check if license is valid
        if (license.IsRevoked)
        {
            await repository.LogValidationAsync(new ValidationLog
            {
                LicenseKey = request.LicenseKey,
                HardwareId = request.HardwareId,
                Action = "activate",
                Success = false,
                Message = "License revoked",
                IpAddress = GetIpAddress(context),
                Timestamp = DateTime.UtcNow
            });
            return Results.Json(new { success = false, message = "License has been revoked" }, statusCode: 403);
        }

        if (license.ExpiryDate < DateTime.UtcNow)
        {
            await repository.LogValidationAsync(new ValidationLog
            {
                LicenseKey = request.LicenseKey,
                HardwareId = request.HardwareId,
                Action = "activate",
                Success = false,
                Message = "License expired",
                IpAddress = GetIpAddress(context),
                Timestamp = DateTime.UtcNow
            });
            return Results.Json(new { success = false, message = "License has expired" }, statusCode: 403);
        }

        // Check if already activated on this hardware
        var existingActivation = await repository.GetActivationAsync(license.Id, request.HardwareId);
        if (existingActivation != null)
        {
            await repository.UpdateLastSeenAsync(existingActivation.Id, DateTime.UtcNow);
            await repository.LogValidationAsync(new ValidationLog
            {
                LicenseKey = request.LicenseKey,
                HardwareId = request.HardwareId,
                Action = "activate",
                Success = true,
                Message = "Already activated",
                IpAddress = GetIpAddress(context),
                Timestamp = DateTime.UtcNow
            });

            return Results.Json(new
            {
                success = true,
                message = "License already activated on this computer",
                license = MapLicenseResponse(license)
            });
        }

        // Check activation limit
        var activations = await repository.GetActivationsAsync(license.Id);
        if (activations.Count >= license.MaxComputers)
        {
            await repository.LogValidationAsync(new ValidationLog
            {
                LicenseKey = request.LicenseKey,
                HardwareId = request.HardwareId,
                Action = "activate",
                Success = false,
                Message = "Activation limit reached",
                IpAddress = GetIpAddress(context),
                Timestamp = DateTime.UtcNow
            });
            return Results.Json(new
            {
                success = false,
                message = $"License activation limit reached ({license.MaxComputers} computers). Please deactivate one to continue.",
                error = "ACTIVATION_LIMIT_REACHED",
                data = new { activeComputers = activations.Select(a => a.ComputerName).ToList() }
            }, statusCode: 403);
        }

        // Add new activation
        var newActivation = new Activation
        {
            LicenseId = license.Id,
            HardwareId = request.HardwareId,
            ComputerName = request.ComputerName,
            IpAddress = GetIpAddress(context),
            ActivatedAt = DateTime.UtcNow,
            LastSeenAt = DateTime.UtcNow,
            IsActive = true
        };

        await repository.AddActivationAsync(newActivation);
        await repository.LogValidationAsync(new ValidationLog
        {
            LicenseKey = request.LicenseKey,
            HardwareId = request.HardwareId,
            Action = "activate",
            Success = true,
            Message = "Activation successful",
            IpAddress = GetIpAddress(context),
            Timestamp = DateTime.UtcNow
        });

        return Results.Json(new
        {
            success = true,
            message = "License activated successfully",
            license = MapLicenseResponse(license)
        });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error activating license: {ex.Message}");
        return Results.Json(new { success = false, message = "Internal server error" }, statusCode: 500);
    }
});

// Validate License
app.MapPost("/api/license/validate", async (HttpContext context) =>
{
    try
    {
        if (!VerifyApiKey(context))
        {
            return Results.Json(new { success = false, message = "Invalid API key" }, statusCode: 401);
        }

        var body = await new StreamReader(context.Request.Body).ReadToEndAsync();
        var request = JsonSerializer.Deserialize<ValidationRequest>(body, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (request == null || string.IsNullOrWhiteSpace(request.LicenseKey))
        {
            return Results.Json(new { success = false, message = "LicenseKey is required" }, statusCode: 400);
        }

        var license = await repository.GetLicenseByKeyAsync(request.LicenseKey);
        if (license == null)
        {
            await repository.LogValidationAsync(new ValidationLog
            {
                LicenseKey = request.LicenseKey,
                HardwareId = request.HardwareId,
                Action = "validate",
                Success = false,
                Message = "License not found",
                IpAddress = GetIpAddress(context),
                Timestamp = DateTime.UtcNow
            });
            return Results.Json(new { valid = false, message = "License not found" });
        }

        var isValid = !license.IsRevoked && license.ExpiryDate >= DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(request.HardwareId))
        {
            var activation = await repository.GetActivationAsync(license.Id, request.HardwareId);
            if (activation != null)
            {
                await repository.UpdateLastSeenAsync(activation.Id, DateTime.UtcNow);
            }
        }

        await repository.LogValidationAsync(new ValidationLog
        {
            LicenseKey = request.LicenseKey,
            HardwareId = request.HardwareId,
            Action = "validate",
            Success = isValid,
            Message = isValid ? "Valid" : "Invalid/Expired",
            IpAddress = GetIpAddress(context),
            Timestamp = DateTime.UtcNow
        });

        var daysRemaining = (license.ExpiryDate - DateTime.UtcNow).Days;

        return Results.Json(new
        {
            valid = isValid,
            expiryDate = license.ExpiryDate,
            daysRemaining = Math.Max(0, daysRemaining),
            message = isValid ? "License is valid" : "License is invalid or expired"
        });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error validating license: {ex.Message}");
        return Results.Json(new { success = false, message = "Internal server error" }, statusCode: 500);
    }
});

// Deactivate License
app.MapPost("/api/license/deactivate", async (HttpContext context) =>
{
    try
    {
        if (!VerifyApiKey(context))
        {
            return Results.Json(new { success = false, message = "Invalid API key" }, statusCode: 401);
        }

        var body = await new StreamReader(context.Request.Body).ReadToEndAsync();
        var request = JsonSerializer.Deserialize<DeactivationRequest>(body, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (request == null || string.IsNullOrWhiteSpace(request.LicenseKey) || string.IsNullOrWhiteSpace(request.HardwareId))
        {
            return Results.Json(new { success = false, message = "LicenseKey and HardwareId are required" }, statusCode: 400);
        }

        var license = await repository.GetLicenseByKeyAsync(request.LicenseKey);
        if (license == null)
        {
            return Results.Json(new { success = false, message = "License not found" }, statusCode: 404);
        }

        await repository.DeactivateAsync(license.Id, request.HardwareId);
        await repository.LogValidationAsync(new ValidationLog
        {
            LicenseKey = request.LicenseKey,
            HardwareId = request.HardwareId,
            Action = "deactivate",
            Success = true,
            Message = "Deactivation successful",
            IpAddress = GetIpAddress(context),
            Timestamp = DateTime.UtcNow
        });

        return Results.Json(new
        {
            success = true,
            message = "License deactivated successfully. You can now activate on a new computer."
        });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error deactivating license: {ex.Message}");
        return Results.Json(new { success = false, message = "Internal server error" }, statusCode: 500);
    }
});

// Create License (Admin endpoint)
app.MapPost("/api/admin/license/create", async (HttpContext context) =>
{
    try
    {
        if (!VerifyApiKey(context))
        {
            return Results.Json(new { success = false, message = "Invalid API key" }, statusCode: 401);
        }

        var body = await new StreamReader(context.Request.Body).ReadToEndAsync();
        var request = JsonSerializer.Deserialize<CreateLicenseRequest>(body, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (request == null || string.IsNullOrWhiteSpace(request.CustomerName))
        {
            return Results.Json(new { success = false, message = "CustomerName is required" }, statusCode: 400);
        }

        // Generate license key
        var licenseKey = GenerateLicenseKey(request.Type, request.MaxComputers, request.CloudEnabled, request.EmailEnabled, request.SmsEnabled, request.ExpiryDate);

        var license = new License
        {
            LicenseKey = licenseKey,
            CustomerName = request.CustomerName,
            Email = request.Email ?? "",
            Type = request.Type,
            MaxComputers = request.MaxComputers,
            CreatedDate = DateTime.UtcNow,
            ExpiryDate = request.ExpiryDate,
            IsRevoked = false,
            CloudEnabled = request.CloudEnabled,
            EmailEnabled = request.EmailEnabled,
            SmsEnabled = request.SmsEnabled
        };

        await repository.CreateLicenseAsync(license);

        return Results.Json(new
        {
            success = true,
            licenseKey = license.LicenseKey,
            message = "License created successfully"
        });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error creating license: {ex.Message}");
        return Results.Json(new { success = false, message = "Internal server error" }, statusCode: 500);
    }
});

string GenerateLicenseKey(string type, int maxComputers, bool cloud, bool email, bool sms, DateTime expiry)
{
    var features = $"{(cloud ? "1" : "0")}{(email ? "1" : "0")}{(sms ? "1" : "0")}";
    var expiryStr = expiry.ToString("yyyyMMdd");
    var random = Guid.NewGuid().ToString("N").Substring(0, 12).ToUpper();
    return $"{type.ToUpper()}-{maxComputers}-{features}-{expiryStr}-{random}";
}

object MapLicenseResponse(License license)
{
    var daysRemaining = (license.ExpiryDate - DateTime.UtcNow).Days;
    return new
    {
        type = license.Type,
        expiryDate = license.ExpiryDate,
        daysRemaining = Math.Max(0, daysRemaining),
        maxComputers = license.MaxComputers,
        features = new
        {
            cloudSync = license.CloudEnabled,
            email = license.EmailEnabled,
            sms = license.SmsEnabled
        }
    };
}

Console.WriteLine($"License Server starting on port {port}...");
Console.WriteLine($"Database path: {dbPath}");
app.Run();

// Request/Response models
public class ActivationRequest
{
    public string LicenseKey { get; set; } = string.Empty;
    public string HardwareId { get; set; } = string.Empty;
    public string? ComputerName { get; set; }
    public string? AppVersion { get; set; }
}

public class ValidationRequest
{
    public string LicenseKey { get; set; } = string.Empty;
    public string? HardwareId { get; set; }
}

public class DeactivationRequest
{
    public string LicenseKey { get; set; } = string.Empty;
    public string HardwareId { get; set; } = string.Empty;
}

public class CreateLicenseRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Type { get; set; } = "BASIC";
    public int MaxComputers { get; set; } = 1;
    public bool CloudEnabled { get; set; } = false;
    public bool EmailEnabled { get; set; } = false;
    public bool SmsEnabled { get; set; } = false;
    public DateTime ExpiryDate { get; set; } = DateTime.UtcNow.AddYears(1);
}
