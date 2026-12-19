using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace AracKiralamaYonetimSistemi.Data;

public class DatabaseService
{
    public string ConnectionString { get; }

    public DatabaseService()
    {
        var dbPath = Path.Combine(AppContext.BaseDirectory, "arac_kiralama.db");
        ConnectionString = $"Data Source={dbPath}";
    }

    public SqliteConnection CreateConnection()
    {
        var conn = new SqliteConnection(ConnectionString);
        conn.Open();

        using var pragmaCmd = conn.CreateCommand();
        pragmaCmd.CommandText = "PRAGMA foreign_keys = ON;";
        pragmaCmd.ExecuteNonQuery();

        return conn;
    }

    public void Initialize()
    {
        using var conn = CreateConnection();

        var createTablesSql = @"
        CREATE TABLE IF NOT EXISTS Users (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            FullName TEXT NOT NULL,
            Email TEXT NOT NULL UNIQUE,
            Password TEXT NOT NULL,
            Phone TEXT NOT NULL,
            Role TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS Vehicles (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Plate TEXT NOT NULL UNIQUE,
            Brand TEXT NOT NULL,
            Model TEXT NOT NULL,
            ModelYear INTEGER NOT NULL,
            Category TEXT NOT NULL,
            FuelType TEXT NOT NULL,
            Transmission TEXT NOT NULL,
            Mileage INTEGER NOT NULL,
            ImagePath TEXT,
            DailyPrice REAL NOT NULL,
            IsActive INTEGER NOT NULL DEFAULT 1,
            IsInMaintenance INTEGER NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS Rentals (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            CustomerId INTEGER NOT NULL,
            VehicleId INTEGER NOT NULL,
            StartDate TEXT NOT NULL,
            EndDate TEXT NOT NULL,
            RentalDays INTEGER NOT NULL,
            DailyPriceSnapshot REAL NOT NULL,
            TotalPrice REAL NOT NULL,
            Status TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,
            DeliveryDate TEXT,
            DeliveryMileage INTEGER,
            DeliveryDamage TEXT,
            ReturnDate TEXT,
            ReturnMileage INTEGER,
            ReturnDamage TEXT,
            FOREIGN KEY (CustomerId) REFERENCES Users(Id),
            FOREIGN KEY (VehicleId) REFERENCES Vehicles(Id)
        );";

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = createTablesSql;
            cmd.ExecuteNonQuery();
        }

        SeedData(conn);
    }

    private void SeedData(SqliteConnection conn)
    {
        var seedUsersSql = @"
        INSERT OR IGNORE INTO Users (FullName, Email, Password, Phone, Role) VALUES
        ('Sistem Yoneticisi', 'admin@demo.com', 'Admin123', '05001112233', 'Yonetici'),
        ('Kiralama Personeli', 'personel@demo.com', 'Personel123', '05002223344', 'Personel'),
        ('Demo Musteri', 'musteri@demo.com', 'Musteri123', '05003334455', 'Musteri');";

        using (var userCmd = conn.CreateCommand())
        {
            userCmd.CommandText = seedUsersSql;
            userCmd.ExecuteNonQuery();
        }

        var seedVehiclesSql = @"
        INSERT OR IGNORE INTO Vehicles (Plate, Brand, Model, ModelYear, Category, FuelType, Transmission, Mileage, ImagePath, DailyPrice, IsActive, IsInMaintenance) VALUES
        ('39ABC101', 'Toyota', 'Corolla', 2023, 'Sedan', 'Hibrit', 'Otomatik', 24500, '', 1650, 1, 0),
        ('34DEF202', 'Renault', 'Clio', 2022, 'Hatchback', 'Benzin', 'Manuel', 41200, '', 1150, 1, 0),
        ('22GHI303', 'Volkswagen', 'Tiguan', 2024, 'SUV', 'Dizel', 'Otomatik', 15800, '', 2400, 1, 0),
        ('16JKL404', 'Fiat', 'Egea', 2021, 'Sedan', 'Dizel', 'Manuel', 68000, '', 1100, 1, 1),
        ('06MNO505', 'Hyundai', 'i20', 2022, 'Hatchback', 'Benzin', 'Otomatik', 33000, '', 1250, 0, 0);";

        using (var vehicleCmd = conn.CreateCommand())
        {
            vehicleCmd.CommandText = seedVehiclesSql;
            vehicleCmd.ExecuteNonQuery();
        }
    }
}