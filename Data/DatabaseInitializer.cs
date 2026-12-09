using Microsoft.Data.Sqlite;

namespace LicenseServer.Data;

public static class DatabaseInitializer
{
    public static void Initialize(string connectionString)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        var createTables = @"
            CREATE TABLE IF NOT EXISTS Licenses (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                LicenseKey TEXT UNIQUE NOT NULL,
                CustomerName TEXT NOT NULL,
                Email TEXT,
                Type TEXT NOT NULL,
                MaxComputers INTEGER DEFAULT 1,
                CreatedDate TEXT NOT NULL,
                ExpiryDate TEXT NOT NULL,
                IsRevoked INTEGER DEFAULT 0,
                CloudEnabled INTEGER DEFAULT 0,
                EmailEnabled INTEGER DEFAULT 0,
                SmsEnabled INTEGER DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS Activations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                LicenseId INTEGER NOT NULL,
                HardwareId TEXT NOT NULL,
                ComputerName TEXT,
                IpAddress TEXT,
                ActivatedAt TEXT NOT NULL,
                LastSeenAt TEXT NOT NULL,
                IsActive INTEGER DEFAULT 1,
                FOREIGN KEY (LicenseId) REFERENCES Licenses(Id)
            );

            CREATE TABLE IF NOT EXISTS ValidationLogs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                LicenseKey TEXT NOT NULL,
                HardwareId TEXT,
                Action TEXT NOT NULL,
                Success INTEGER NOT NULL,
                Message TEXT,
                IpAddress TEXT,
                Timestamp TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS idx_licenses_key ON Licenses(LicenseKey);
            CREATE INDEX IF NOT EXISTS idx_activations_license ON Activations(LicenseId);
            CREATE INDEX IF NOT EXISTS idx_activations_hardware ON Activations(HardwareId);
        ";

        using var command = connection.CreateCommand();
        command.CommandText = createTables;
        command.ExecuteNonQuery();
    }
}
