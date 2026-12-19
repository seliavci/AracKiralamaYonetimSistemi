using System;

namespace AracKiralamaYonetimSistemi.Models;

public static class UserRoles
{
    public const string Customer = "Musteri";
    public const string Staff = "Personel";
    public const string Admin = "Yonetici";
}

public static class RentalStatuses
{
    public const string Pending = "Beklemede";
    public const string Approved = "Onaylandi";
    public const string Rented = "Kiralandi";
    public const string Returned = "Iade Edildi";
    public const string Rejected = "Reddedildi";
    public const string Cancelled = "Iptal Edildi";
}

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = UserRoles.Customer;
}

public class Vehicle
{
    public int Id { get; set; }
    public string Plate { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int ModelYear { get; set; }
    public string Category { get; set; } = string.Empty;
    public string FuelType { get; set; } = string.Empty;
    public string Transmission { get; set; } = string.Empty;
    public int Mileage { get; set; }
    public string ImagePath { get; set; } = string.Empty;
    public decimal DailyPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsInMaintenance { get; set; } = false;

    public string DisplayStatus
    {
        get
        {
            if (!IsActive) return "Pasif";
            if (IsInMaintenance) return "Bakimda";
            return "Musait";
        }
    }
}

public class Rental
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int VehicleId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int RentalDays { get; set; }
    public decimal DailyPriceSnapshot { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = RentalStatuses.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string PickupLocation { get; set; } = "Merkez Ofis";
    public string DropoffLocation { get; set; } = "Merkez Ofis";
    public string PickupTime { get; set; } = "10:00";
    public string DropoffTime { get; set; } = "10:00";

    public DateTime? DeliveryDate { get; set; }
    public int? DeliveryMileage { get; set; }
    public string? DeliveryDamage { get; set; }

    public DateTime? ReturnDate { get; set; }
    public int? ReturnMileage { get; set; }
    public string? ReturnDamage { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public string VehicleSummary { get; set; } = string.Empty;

    public bool IsOverdue =>
        Status == RentalStatuses.Rented &&
        ReturnDate == null &&
        DateTime.Today > EndDate.Date;
}