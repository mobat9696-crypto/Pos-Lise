using Dapper;
using LicenseServer.Models;
using Microsoft.Data.Sqlite;

namespace LicenseServer.Data;

public class LicenseRepository
{
    private readonly string _connectionString;

    public LicenseRepository(string connectionString)
    {
        _connectionString = connectionString;
        DatabaseInitializer.Initialize(connectionString);
    }

    public async Task<License?> GetLicenseByKeyAsync(string licenseKey)
    {
        using var connection = new SqliteConnection(_connectionString);
        return await connection.QuerySingleOrDefaultAsync<License>(
            "SELECT * FROM Licenses WHERE LicenseKey = @LicenseKey",
            new { LicenseKey = licenseKey });
    }

    public async Task<List<Activation>> GetActivationsAsync(int licenseId)
    {
        using var connection = new SqliteConnection(_connectionString);
        return (await connection.QueryAsync<Activation>(
            "SELECT * FROM Activations WHERE LicenseId = @LicenseId AND IsActive = 1",
            new { LicenseId = licenseId })).ToList();
    }

    public async Task<Activation?> GetActivationAsync(int licenseId, string hardwareId)
    {
        using var connection = new SqliteConnection(_connectionString);
        return await connection.QuerySingleOrDefaultAsync<Activation>(
            "SELECT * FROM Activations WHERE LicenseId = @LicenseId AND HardwareId = @HardwareId",
            new { LicenseId = licenseId, HardwareId = hardwareId });
    }

    public async Task<int> AddActivationAsync(Activation activation)
    {
        using var connection = new SqliteConnection(_connectionString);
        return await connection.ExecuteAsync(@"
            INSERT INTO Activations (LicenseId, HardwareId, ComputerName, IpAddress, ActivatedAt, LastSeenAt, IsActive)
            VALUES (@LicenseId, @HardwareId, @ComputerName, @IpAddress, @ActivatedAt, @LastSeenAt, @IsActive)",
            activation);
    }

    public async Task UpdateLastSeenAsync(int activationId, DateTime lastSeen)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.ExecuteAsync(
            "UPDATE Activations SET LastSeenAt = @LastSeen WHERE Id = @Id",
            new { Id = activationId, LastSeen = lastSeen.ToString("O") });
    }

    public async Task DeactivateAsync(int licenseId, string hardwareId)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.ExecuteAsync(
            "UPDATE Activations SET IsActive = 0 WHERE LicenseId = @LicenseId AND HardwareId = @HardwareId",
            new { LicenseId = licenseId, HardwareId = hardwareId });
    }

    public async Task LogValidationAsync(ValidationLog log)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.ExecuteAsync(@"
            INSERT INTO ValidationLogs (LicenseKey, HardwareId, Action, Success, Message, IpAddress, Timestamp)
            VALUES (@LicenseKey, @HardwareId, @Action, @Success, @Message, @IpAddress, @Timestamp)",
            log);
    }

    public async Task<int> AddLicenseAsync(License license)
    {
        using var connection = new SqliteConnection(_connectionString);
        return await connection.QuerySingleAsync<int>(@"
            INSERT INTO Licenses (LicenseKey, CustomerName, Email, Type, MaxComputers, CreatedDate, ExpiryDate, 
                                  IsRevoked, CloudEnabled, EmailEnabled, SmsEnabled)
            VALUES (@LicenseKey, @CustomerName, @Email, @Type, @MaxComputers, @CreatedDate, @ExpiryDate,
                    @IsRevoked, @CloudEnabled, @EmailEnabled, @SmsEnabled);
            SELECT last_insert_rowid();", license);
    }
}
