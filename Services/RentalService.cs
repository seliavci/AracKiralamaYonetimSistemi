using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AracKiralamaYonetimSistemi.Data;
using AracKiralamaYonetimSistemi.Models;
using Microsoft.Data.Sqlite;

namespace AracKiralamaYonetimSistemi.Services;

public record ServiceResult(bool Success, string Message);

public record AdminDashboardStats(
    int TotalVehicles,
    int ActiveVehicles,
    int MaintenanceVehicles,
    int PendingRentals,
    int ActiveRentals,
    decimal CompletedRevenue);

public class RentalService
{
    private readonly DatabaseService _db;

    public RentalService(DatabaseService db)
    {
        _db = db;
    }

    private static string NormalizeStatus(string? status) => RentalStatuses.Normalize(status);

    public ServiceResult ValidateRegistration(string fullName, string email, string password, string phone)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return new ServiceResult(false, "Ad-soyad alanı boş bırakılamaz.");

        if (string.IsNullOrWhiteSpace(email))
            return new ServiceResult(false, "E-posta alanı boş bırakılamaz.");

        if (!Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            return new ServiceResult(false, "Geçerli bir e-posta adresi giriniz.");

        if (string.IsNullOrWhiteSpace(password))
            return new ServiceResult(false, "Parola alanı boş bırakılamaz.");

        if (password.Length < 8 ||
            !password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit))
        {
            return new ServiceResult(false, "Parola en az 8 karakter olmalı ve bir büyük harf, bir küçük harf ile bir sayı içermelidir.");
        }

        if (string.IsNullOrWhiteSpace(phone))
            return new ServiceResult(false, "Telefon alanı boş bırakılamaz.");

        var trimmedPhone = phone.Trim();
        var digitsOnly = new string(trimmedPhone.Where(char.IsDigit).ToArray());
        if (!Regex.IsMatch(trimmedPhone, @"^[\d\s+\-()]+$") || digitsOnly.Length < 10 || digitsOnly.Length > 13)
            return new ServiceResult(false, "Geçerli bir telefon numarası giriniz (ör. 05XXXXXXXXX).");

        return new ServiceResult(true, "Doğrulama başarılı.");
    }

    public (bool Success, string Message, User? User) RegisterCustomer(string fullName, string email, string password, string phone)
    {
        var check = ValidateRegistration(fullName, email, password, phone);
        if (!check.Success)
            return (false, check.Message, null);

        using var conn = _db.CreateConnection();

        using (var existsCmd = conn.CreateCommand())
        {
            existsCmd.CommandText = "SELECT COUNT(*) FROM Users WHERE LOWER(Email) = LOWER(@Email);";
            existsCmd.Parameters.AddWithValue("@Email", email.Trim());
            var count = Convert.ToInt32(existsCmd.ExecuteScalar());
            if (count > 0)
                return (false, "Bu e-posta adresi ile zaten kayıtlı bir kullanıcı var.", null);
        }

        using var insertCmd = conn.CreateCommand();
        insertCmd.CommandText = @"
        INSERT INTO Users (FullName, Email, Password, Phone, Role)
        VALUES (@FullName, @Email, @Password, @Phone, @Role);
        SELECT last_insert_rowid();";
        insertCmd.Parameters.AddWithValue("@FullName", fullName.Trim());
        insertCmd.Parameters.AddWithValue("@Email", email.Trim());
        insertCmd.Parameters.AddWithValue("@Password", password);
        insertCmd.Parameters.AddWithValue("@Phone", phone.Trim());
        insertCmd.Parameters.AddWithValue("@Role", UserRoles.Customer);

        var newId = Convert.ToInt32(insertCmd.ExecuteScalar());
        var user = new User
        {
            Id = newId,
            FullName = fullName.Trim(),
            Email = email.Trim(),
            Password = password,
            Phone = phone.Trim(),
            Role = UserRoles.Customer
        };

        return (true, "Kayıt başarıyla tamamlandı.", user);
    }

    public (bool Success, string Message, User? User) Login(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return (false, "E-posta ve şifre alanları boş bırakılamaz.", null);

        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
        SELECT Id, FullName, Email, Password, Phone, Role
        FROM Users
        WHERE LOWER(Email) = LOWER(@Email) AND Password = @Password
        LIMIT 1;";
        cmd.Parameters.AddWithValue("@Email", email.Trim());
        cmd.Parameters.AddWithValue("@Password", password);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return (false, "E-posta veya şifre hatalı.", null);

        var user = new User
        {
            Id = reader.GetInt32(0),
            FullName = reader.GetString(1),
            Email = reader.GetString(2),
            Password = reader.GetString(3),
            Phone = reader.GetString(4),
            Role = reader.GetString(5)
        };

        return (true, "Giriş başarılı.", user);
    }

    public ServiceResult ValidateVehicleInput(string plate, string brand, string model, int modelYear, string category, int mileage, decimal dailyPrice)
    {
        if (string.IsNullOrWhiteSpace(plate))
            return new ServiceResult(false, "Plaka alanı boş bırakılamaz.");

        if (string.IsNullOrWhiteSpace(brand) || string.IsNullOrWhiteSpace(model) || string.IsNullOrWhiteSpace(category))
            return new ServiceResult(false, "Marka, model ve kategori alanları boş bırakılamaz.");

        if (modelYear < 1950 || modelYear > DateTime.Today.Year + 1)
            return new ServiceResult(false, "Geçerli bir model yılı giriniz.");

        if (mileage < 0)
            return new ServiceResult(false, "Kilometre negatif olamaz.");

        if (dailyPrice <= 0)
            return new ServiceResult(false, "Günlük ücret pozitif olmalıdır.");

        return new ServiceResult(true, "Araç bilgileri geçerli.");
    }

    public bool IsPlateDuplicate(string plate, int? excludeVehicleId = null)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();

        if (excludeVehicleId.HasValue)
        {
            cmd.CommandText = "SELECT COUNT(*) FROM Vehicles WHERE UPPER(REPLACE(Plate, ' ', '')) = UPPER(REPLACE(@Plate, ' ', '')) AND Id != @Id;";
            cmd.Parameters.AddWithValue("@Id", excludeVehicleId.Value);
        }
        else
        {
            cmd.CommandText = "SELECT COUNT(*) FROM Vehicles WHERE UPPER(REPLACE(Plate, ' ', '')) = UPPER(REPLACE(@Plate, ' ', ''));";
        }

        cmd.Parameters.AddWithValue("@Plate", plate.Trim());
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int? GetVehicleMileage(int vehicleId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Mileage FROM Vehicles WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", vehicleId);
        var result = cmd.ExecuteScalar();
        return result == null || result == DBNull.Value ? null : Convert.ToInt32(result);
    }

    public ServiceResult ValidateRentalDates(DateTime startDate, DateTime endDate)
    {
        var start = startDate.Date;
        var end = endDate.Date;

        if (start < DateTime.Today)
            return new ServiceResult(false, "Başlangıç tarihi geçmişte olamaz.");

        if (end <= start)
            return new ServiceResult(false, "Bitiş tarihi başlangıç tarihine eşit veya önce olamaz.");

        return new ServiceResult(true, "Tarih aralığı uygun.");
    }

    private bool HasActiveUnreturnedRental(SqliteConnection conn, int vehicleId, int? ignoreRentalId = null)
    {
        using var cmd = conn.CreateCommand();
        var sql = "SELECT Status, ReturnDate FROM Rentals WHERE VehicleId = @VehicleId";
        if (ignoreRentalId.HasValue)
            sql += " AND Id != @IgnoreId";
        sql += ";";

        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
        if (ignoreRentalId.HasValue)
            cmd.Parameters.AddWithValue("@IgnoreId", ignoreRentalId.Value);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var norm = NormalizeStatus(reader.GetString(0));
            var returnDateIsNull = reader.IsDBNull(1);
            if (norm == "kiralandi" && returnDateIsNull)
                return true;
        }

        return false;
    }

    public bool HasDateConflict(int vehicleId, DateTime startDate, DateTime endDate, int? ignoreRentalId = null)
    {
        var s = startDate.Date;
        var e = endDate.Date;
        var today = DateTime.Today;

        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();

        var sql = @"
        SELECT Status, StartDate, EndDate, ReturnDate
        FROM Rentals
        WHERE VehicleId = @VehicleId";

        if (ignoreRentalId.HasValue)
            sql += " AND Id != @IgnoreId";

        sql += ";";

        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
        if (ignoreRentalId.HasValue)
            cmd.Parameters.AddWithValue("@IgnoreId", ignoreRentalId.Value);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var norm = NormalizeStatus(reader.GetString(0));
            if (norm is not ("onaylandi" or "kiralandi"))
                continue;

            var existingStart = DateTime.Parse(reader.GetString(1)).Date;
            var existingEnd = DateTime.Parse(reader.GetString(2)).Date;
            var returnDateIsNull = reader.IsDBNull(3);

            // Standart tarih araligi cakismasi (bitis gunu haric)
            if (s < existingEnd && e > existingStart)
                return true;

            // Iadesi gecikmis aktif kiralama henuz donmedigi icin bugunu kapsayan taleplerle cakisir
            if (norm == "kiralandi" && returnDateIsNull && existingEnd < today && s <= today)
                return true;
        }

        return false;
    }

    public ServiceResult CheckVehicleAvailability(int vehicleId, DateTime startDate, DateTime endDate, int? ignoreRentalId = null)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT IsActive, IsInMaintenance FROM Vehicles WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", vehicleId);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return new ServiceResult(false, "Araç bulunamadı.");

        var isActive = reader.GetInt32(0) == 1;
        var isInMaintenance = reader.GetInt32(1) == 1;

        if (!isActive || isInMaintenance)
            return new ServiceResult(false, "Bu araç seçilen tarih aralığında müsait değildir.");

        if (HasDateConflict(vehicleId, startDate, endDate, ignoreRentalId))
            return new ServiceResult(false, "Bu araç seçilen tarih aralığında müsait değildir.");

        return new ServiceResult(true, "Araç seçilen tarih aralığında müsait.");
    }

    public ServiceResult CreateRentalRequest(
        int customerId,
        int vehicleId,
        DateTime startDate,
        DateTime endDate,
        string pickupLocation = "Merkez Ofis",
        string dropoffLocation = "Merkez Ofis",
        string pickupTime = "10:00",
        string dropoffTime = "10:00")
    {
        var dateCheck = ValidateRentalDates(startDate, endDate);
        if (!dateCheck.Success)
            return dateCheck;

        var availCheck = CheckVehicleAvailability(vehicleId, startDate, endDate);
        if (!availCheck.Success)
            return availCheck;

        using var conn = _db.CreateConnection();

        decimal dailyPrice;
        using (var priceCmd = conn.CreateCommand())
        {
            priceCmd.CommandText = "SELECT DailyPrice FROM Vehicles WHERE Id = @Id;";
            priceCmd.Parameters.AddWithValue("@Id", vehicleId);
            var obj = priceCmd.ExecuteScalar();
            if (obj == null)
                return new ServiceResult(false, "Araç bulunamadı.");
            dailyPrice = Convert.ToDecimal(obj);
        }

        var days = (endDate.Date - startDate.Date).Days;
        if (days <= 0)
            return new ServiceResult(false, "Kiralama süresi en az 1 gün olmalıdır.");

        var totalPrice = days * dailyPrice;

        using var insertCmd = conn.CreateCommand();
        insertCmd.CommandText = @"
        INSERT INTO Rentals (CustomerId, VehicleId, StartDate, EndDate, RentalDays, DailyPriceSnapshot, TotalPrice, Status, CreatedAt, PickupLocation, DropoffLocation, PickupTime, DropoffTime)
        VALUES (@CustomerId, @VehicleId, @StartDate, @EndDate, @RentalDays, @DailyPrice, @TotalPrice, @Status, @CreatedAt, @PickupLocation, @DropoffLocation, @PickupTime, @DropoffTime);";
        insertCmd.Parameters.AddWithValue("@CustomerId", customerId);
        insertCmd.Parameters.AddWithValue("@VehicleId", vehicleId);
        insertCmd.Parameters.AddWithValue("@StartDate", startDate.Date.ToString("yyyy-MM-dd"));
        insertCmd.Parameters.AddWithValue("@EndDate", endDate.Date.ToString("yyyy-MM-dd"));
        insertCmd.Parameters.AddWithValue("@RentalDays", days);
        insertCmd.Parameters.AddWithValue("@DailyPrice", dailyPrice);
        insertCmd.Parameters.AddWithValue("@TotalPrice", totalPrice);
        insertCmd.Parameters.AddWithValue("@Status", RentalStatuses.Pending);
        insertCmd.Parameters.AddWithValue("@CreatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        insertCmd.Parameters.AddWithValue("@PickupLocation", string.IsNullOrWhiteSpace(pickupLocation) ? "Merkez Ofis" : pickupLocation.Trim());
        insertCmd.Parameters.AddWithValue("@DropoffLocation", string.IsNullOrWhiteSpace(dropoffLocation) ? "Merkez Ofis" : dropoffLocation.Trim());
        insertCmd.Parameters.AddWithValue("@PickupTime", string.IsNullOrWhiteSpace(pickupTime) ? "10:00" : pickupTime.Trim());
        insertCmd.Parameters.AddWithValue("@DropoffTime", string.IsNullOrWhiteSpace(dropoffTime) ? "10:00" : dropoffTime.Trim());
        insertCmd.ExecuteNonQuery();

        return new ServiceResult(true, $"Kiralama talebi oluşturuldu. Süre: {days} gün, Toplam Ücret: {totalPrice:N2} TL");
    }

    public ServiceResult CancelPendingRental(int rentalId, int customerId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT CustomerId, Status FROM Rentals WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", rentalId);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return new ServiceResult(false, "Talep bulunamadı.");

        var ownerId = reader.GetInt32(0);
        var status = reader.GetString(1);
        reader.Close();

        if (ownerId != customerId)
            return new ServiceResult(false, "Yalnızca kendi talebinizi iptal edebilirsiniz.");

        if (NormalizeStatus(status) != "beklemede")
            return new ServiceResult(false, "Yalnızca 'Beklemede' olan talepler iptal edilebilir.");

        using var updateCmd = conn.CreateCommand();
        updateCmd.CommandText = "UPDATE Rentals SET Status = @Status WHERE Id = @Id;";
        updateCmd.Parameters.AddWithValue("@Status", RentalStatuses.Cancelled);
        updateCmd.Parameters.AddWithValue("@Id", rentalId);
        updateCmd.ExecuteNonQuery();

        return new ServiceResult(true, "Kiralama talebi iptal edildi.");
    }

    public ServiceResult ApproveRental(int rentalId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT VehicleId, StartDate, EndDate, Status FROM Rentals WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", rentalId);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return new ServiceResult(false, "Talep bulunamadı.");

        var vehicleId = reader.GetInt32(0);
        var startDate = DateTime.Parse(reader.GetString(1));
        var endDate = DateTime.Parse(reader.GetString(2));
        var status = reader.GetString(3);
        reader.Close();

        if (NormalizeStatus(status) != "beklemede")
            return new ServiceResult(false, "Yalnızca 'Beklemede' olan talepler onaylanabilir.");

        var availCheck = CheckVehicleAvailability(vehicleId, startDate, endDate, ignoreRentalId: rentalId);
        if (!availCheck.Success)
            return availCheck;

        using var updateCmd = conn.CreateCommand();
        updateCmd.CommandText = "UPDATE Rentals SET Status = @Status WHERE Id = @Id;";
        updateCmd.Parameters.AddWithValue("@Status", RentalStatuses.Approved);
        updateCmd.Parameters.AddWithValue("@Id", rentalId);
        updateCmd.ExecuteNonQuery();

        return new ServiceResult(true, "Talep onaylandı.");
    }

    public ServiceResult RejectRental(int rentalId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Status FROM Rentals WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", rentalId);
        var status = cmd.ExecuteScalar()?.ToString();

        if (status == null)
            return new ServiceResult(false, "Talep bulunamadı.");

        if (NormalizeStatus(status) != "beklemede")
            return new ServiceResult(false, "Yalnızca 'Beklemede' olan talepler reddedilebilir.");

        using var updateCmd = conn.CreateCommand();
        updateCmd.CommandText = "UPDATE Rentals SET Status = @Status WHERE Id = @Id;";
        updateCmd.Parameters.AddWithValue("@Status", RentalStatuses.Rejected);
        updateCmd.Parameters.AddWithValue("@Id", rentalId);
        updateCmd.ExecuteNonQuery();

        return new ServiceResult(true, "Talep reddedildi.");
    }

    public ServiceResult DeliverVehicle(int rentalId, int deliveryMileage, string? deliveryDamage)
    {
        if (deliveryMileage < 0)
            return new ServiceResult(false, "Teslim kilometresi negatif olamaz.");

        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT VehicleId, Status, EndDate, DeliveryDate FROM Rentals WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", rentalId);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return new ServiceResult(false, "Kiralama kaydı bulunamadı.");

        var vehicleId = reader.GetInt32(0);
        var status = reader.GetString(1);
        var endDate = DateTime.Parse(reader.GetString(2));
        var alreadyDelivered = !reader.IsDBNull(3);
        reader.Close();

        if (alreadyDelivered || NormalizeStatus(status) == "kiralandi")
            return new ServiceResult(false, "Bu araç zaten teslim edilmiş; yeniden teslim edilemez.");

        if (NormalizeStatus(status) != "onaylandi")
            return new ServiceResult(false, "Yalnızca 'Onaylandı' durumundaki kiralamalar teslim edilebilir.");

        if (DateTime.Today > endDate.Date)
            return new ServiceResult(false, "Planlanan bitiş tarihi geçmiş bir kiralama teslim edilemez.");

        using (var vehicleCmd = conn.CreateCommand())
        {
            vehicleCmd.CommandText = "SELECT IsActive, IsInMaintenance, Mileage FROM Vehicles WHERE Id = @Id;";
            vehicleCmd.Parameters.AddWithValue("@Id", vehicleId);
            using var vr = vehicleCmd.ExecuteReader();
            if (!vr.Read())
                return new ServiceResult(false, "Araç bulunamadı.");

            var isActive = vr.GetInt32(0) == 1;
            var isInMaintenance = vr.GetInt32(1) == 1;
            var currentMileage = vr.GetInt32(2);

            if (!isActive || isInMaintenance)
                return new ServiceResult(false, "Pasif veya bakımdaki bir araç teslim edilemez.");

            if (deliveryMileage < currentMileage)
                return new ServiceResult(false, $"Teslim kilometresi aracın mevcut kilometresinden ({currentMileage:N0} km) düşük olamaz.");
        }

        if (HasActiveUnreturnedRental(conn, vehicleId, ignoreRentalId: rentalId))
            return new ServiceResult(false, "Bu araç henüz iade edilmemiş aktif veya gecikmiş bir kiralamada olduğu için yeniden teslim edilemez.");

        using var tx = conn.BeginTransaction();
        try
        {
            using var updateRental = conn.CreateCommand();
            updateRental.Transaction = tx;
            updateRental.CommandText = @"
            UPDATE Rentals
            SET Status = @Status,
                DeliveryDate = @DeliveryDate,
                DeliveryMileage = @DeliveryMileage,
                DeliveryDamage = @DeliveryDamage
            WHERE Id = @Id;";
            updateRental.Parameters.AddWithValue("@Status", RentalStatuses.Rented);
            updateRental.Parameters.AddWithValue("@DeliveryDate", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            updateRental.Parameters.AddWithValue("@DeliveryMileage", deliveryMileage);
            updateRental.Parameters.AddWithValue("@DeliveryDamage", (object?)deliveryDamage?.Trim() ?? DBNull.Value);
            updateRental.Parameters.AddWithValue("@Id", rentalId);
            updateRental.ExecuteNonQuery();

            using var updateVehicle = conn.CreateCommand();
            updateVehicle.Transaction = tx;
            updateVehicle.CommandText = "UPDATE Vehicles SET Mileage = @Mileage WHERE Id = @VehicleId;";
            updateVehicle.Parameters.AddWithValue("@Mileage", deliveryMileage);
            updateVehicle.Parameters.AddWithValue("@VehicleId", vehicleId);
            updateVehicle.ExecuteNonQuery();

            tx.Commit();
            return new ServiceResult(true, "Araç müşteriye teslim edildi.");
        }
        catch (Exception ex)
        {
            tx.Rollback();
            return new ServiceResult(false, "Teslim sırasında hata oluştu: " + ex.Message);
        }
    }

    public ServiceResult ReturnVehicle(int rentalId, int returnMileage, string? returnDamage)
    {
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT VehicleId, Status, DeliveryMileage FROM Rentals WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", rentalId);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return new ServiceResult(false, "Kiralama kaydı bulunamadı.");

        var vehicleId = reader.GetInt32(0);
        var status = reader.GetString(1);
        var deliveryMileage = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
        reader.Close();

        if (NormalizeStatus(status) != "kiralandi")
            return new ServiceResult(false, "Yalnızca 'Kiralandı' durumundaki araçlar iade alınabilir.");

        if (returnMileage < deliveryMileage)
            return new ServiceResult(false, $"İade kilometresi ({returnMileage:N0}) teslim kilometresinden ({deliveryMileage:N0}) düşük olamaz.");

        using var tx = conn.BeginTransaction();
        try
        {
            using var updateRental = conn.CreateCommand();
            updateRental.Transaction = tx;
            updateRental.CommandText = @"
            UPDATE Rentals
            SET Status = @Status,
                ReturnDate = @ReturnDate,
                ReturnMileage = @ReturnMileage,
                ReturnDamage = @ReturnDamage
            WHERE Id = @Id;";
            updateRental.Parameters.AddWithValue("@Status", RentalStatuses.Returned);
            updateRental.Parameters.AddWithValue("@ReturnDate", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            updateRental.Parameters.AddWithValue("@ReturnMileage", returnMileage);
            updateRental.Parameters.AddWithValue("@ReturnDamage", (object?)returnDamage?.Trim() ?? DBNull.Value);
            updateRental.Parameters.AddWithValue("@Id", rentalId);
            updateRental.ExecuteNonQuery();

            using var updateVehicle = conn.CreateCommand();
            updateVehicle.Transaction = tx;
            updateVehicle.CommandText = "UPDATE Vehicles SET Mileage = @Mileage WHERE Id = @VehicleId;";
            updateVehicle.Parameters.AddWithValue("@Mileage", returnMileage);
            updateVehicle.Parameters.AddWithValue("@VehicleId", vehicleId);
            updateVehicle.ExecuteNonQuery();

            tx.Commit();
            return new ServiceResult(true, "Araç iade alındı ve kiralama tamamlandı.");
        }
        catch (Exception ex)
        {
            tx.Rollback();
            return new ServiceResult(false, "İade sırasında hata oluştu: " + ex.Message);
        }
    }

    public List<Vehicle> GetVehicles(
        string? searchText = null,
        string? category = null,
        string? fuelType = null,
        string? transmission = null,
        decimal? maxDailyPrice = null,
        bool onlyAvailableForCustomer = false)
    {
        var list = new List<Vehicle>();
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();

        var sql = @"
        SELECT Id, Plate, Brand, Model, ModelYear, Category, FuelType, Transmission, Mileage, ImagePath, DailyPrice, IsActive, IsInMaintenance
        FROM Vehicles
        WHERE 1=1";

        if (onlyAvailableForCustomer)
        {
            sql += " AND IsActive = 1 AND IsInMaintenance = 0";
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            sql += " AND (LOWER(Brand) LIKE @Search OR LOWER(Model) LIKE @Search OR LOWER(Plate) LIKE @Search)";
            cmd.Parameters.AddWithValue("@Search", "%" + searchText.Trim().ToLower() + "%");
        }

        if (!string.IsNullOrWhiteSpace(category) && category != "Tümü" && category != "Tumu")
        {
            sql += " AND LOWER(Category) = LOWER(@Category)";
            cmd.Parameters.AddWithValue("@Category", category.Trim());
        }

        if (!string.IsNullOrWhiteSpace(fuelType) && fuelType != "Tümü" && fuelType != "Tumu")
        {
            sql += " AND LOWER(FuelType) = LOWER(@FuelType)";
            cmd.Parameters.AddWithValue("@FuelType", fuelType.Trim());
        }

        if (!string.IsNullOrWhiteSpace(transmission) && transmission != "Tümü" && transmission != "Tumu")
        {
            sql += " AND LOWER(Transmission) = LOWER(@Transmission)";
            cmd.Parameters.AddWithValue("@Transmission", transmission.Trim());
        }

        if (maxDailyPrice.HasValue && maxDailyPrice.Value > 0)
        {
            sql += " AND DailyPrice <= @MaxPrice";
            cmd.Parameters.AddWithValue("@MaxPrice", maxDailyPrice.Value);
        }

        sql += " ORDER BY Brand, Model;";
        cmd.CommandText = sql;

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Vehicle
            {
                Id = reader.GetInt32(0),
                Plate = reader.GetString(1),
                Brand = reader.GetString(2),
                Model = reader.GetString(3),
                ModelYear = reader.GetInt32(4),
                Category = reader.GetString(5),
                FuelType = reader.GetString(6),
                Transmission = reader.GetString(7),
                Mileage = reader.GetInt32(8),
                ImagePath = reader.IsDBNull(9) ? string.Empty : reader.GetString(9),
                DailyPrice = reader.GetDecimal(10),
                IsActive = reader.GetInt32(11) == 1,
                IsInMaintenance = reader.GetInt32(12) == 1
            });
        }

        return list;
    }

    public List<Rental> GetCustomerRentals(int customerId)
    {
        var list = new List<Rental>();
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
        SELECT r.Id, r.CustomerId, r.VehicleId, r.StartDate, r.EndDate, r.RentalDays,
               r.DailyPriceSnapshot, r.TotalPrice, r.Status, r.CreatedAt,
               r.DeliveryDate, r.DeliveryMileage, r.DeliveryDamage,
               r.ReturnDate, r.ReturnMileage, r.ReturnDamage,
               u.FullName,
               v.Plate || ' - ' || v.Brand || ' ' || v.Model,
               r.PickupLocation, r.DropoffLocation, r.PickupTime, r.DropoffTime,
               u.Phone, u.Email
        FROM Rentals r
        JOIN Users u ON r.CustomerId = u.Id
        JOIN Vehicles v ON r.VehicleId = v.Id
        WHERE r.CustomerId = @CustomerId
        ORDER BY r.Id DESC;";
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(MapRental(reader));
        }

        return list;
    }

    public List<Rental> GetAllRentalsForStaff()
    {
        var list = new List<Rental>();
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
        SELECT r.Id, r.CustomerId, r.VehicleId, r.StartDate, r.EndDate, r.RentalDays,
               r.DailyPriceSnapshot, r.TotalPrice, r.Status, r.CreatedAt,
               r.DeliveryDate, r.DeliveryMileage, r.DeliveryDamage,
               r.ReturnDate, r.ReturnMileage, r.ReturnDamage,
               u.FullName,
               v.Plate || ' - ' || v.Brand || ' ' || v.Model,
               r.PickupLocation, r.DropoffLocation, r.PickupTime, r.DropoffTime,
               u.Phone, u.Email
        FROM Rentals r
        JOIN Users u ON r.CustomerId = u.Id
        JOIN Vehicles v ON r.VehicleId = v.Id
        ORDER BY r.Id DESC;";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(MapRental(reader));
        }

        return list;
    }

    public ServiceResult AddVehicle(
        string plate,
        string brand,
        string model,
        int modelYear,
        string category,
        string fuelType,
        string transmission,
        int mileage,
        decimal dailyPrice,
        bool isActive,
        bool isInMaintenance,
        string imagePath = "")
    {
        var check = ValidateVehicleInput(plate, brand, model, modelYear, category, mileage, dailyPrice);
        if (!check.Success)
            return check;

        if (IsPlateDuplicate(plate))
            return new ServiceResult(false, "Bu plaka ile kayıtlı başka bir araç zaten var.");

        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
        INSERT INTO Vehicles (Plate, Brand, Model, ModelYear, Category, FuelType, Transmission, Mileage, ImagePath, DailyPrice, IsActive, IsInMaintenance)
        VALUES (@Plate, @Brand, @Model, @ModelYear, @Category, @FuelType, @Transmission, @Mileage, @ImagePath, @DailyPrice, @IsActive, @IsInMaintenance);";
        cmd.Parameters.AddWithValue("@Plate", plate.Trim().ToUpperInvariant());
        cmd.Parameters.AddWithValue("@Brand", brand.Trim());
        cmd.Parameters.AddWithValue("@Model", model.Trim());
        cmd.Parameters.AddWithValue("@ModelYear", modelYear);
        cmd.Parameters.AddWithValue("@Category", category);
        cmd.Parameters.AddWithValue("@FuelType", fuelType);
        cmd.Parameters.AddWithValue("@Transmission", transmission);
        cmd.Parameters.AddWithValue("@Mileage", mileage);
        cmd.Parameters.AddWithValue("@ImagePath", imagePath?.Trim() ?? string.Empty);
        cmd.Parameters.AddWithValue("@DailyPrice", dailyPrice);
        cmd.Parameters.AddWithValue("@IsActive", isActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@IsInMaintenance", isInMaintenance ? 1 : 0);
        cmd.ExecuteNonQuery();

        return new ServiceResult(true, "Yeni araç filoya eklendi.");
    }

    public ServiceResult UpdateVehicle(
        int vehicleId,
        string plate,
        string brand,
        string model,
        int modelYear,
        string category,
        string fuelType,
        string transmission,
        int mileage,
        decimal dailyPrice,
        bool isActive,
        bool isInMaintenance,
        string imagePath = "")
    {
        var check = ValidateVehicleInput(plate, brand, model, modelYear, category, mileage, dailyPrice);
        if (!check.Success)
            return check;

        if (IsPlateDuplicate(plate, excludeVehicleId: vehicleId))
            return new ServiceResult(false, "Bu plaka başka bir araçta kullanımda.");

        using var conn = _db.CreateConnection();

        if ((!isActive || isInMaintenance) && HasActiveUnreturnedRental(conn, vehicleId))
            return new ServiceResult(false, "Şu anda kirada olan bir araç pasife veya bakıma alınamaz.");

        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
        UPDATE Vehicles
        SET Plate = @Plate,
            Brand = @Brand,
            Model = @Model,
            ModelYear = @ModelYear,
            Category = @Category,
            FuelType = @FuelType,
            Transmission = @Transmission,
            Mileage = @Mileage,
            ImagePath = @ImagePath,
            DailyPrice = @DailyPrice,
            IsActive = @IsActive,
            IsInMaintenance = @IsInMaintenance
        WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Plate", plate.Trim().ToUpperInvariant());
        cmd.Parameters.AddWithValue("@Brand", brand.Trim());
        cmd.Parameters.AddWithValue("@Model", model.Trim());
        cmd.Parameters.AddWithValue("@ModelYear", modelYear);
        cmd.Parameters.AddWithValue("@Category", category);
        cmd.Parameters.AddWithValue("@FuelType", fuelType);
        cmd.Parameters.AddWithValue("@Transmission", transmission);
        cmd.Parameters.AddWithValue("@Mileage", mileage);
        cmd.Parameters.AddWithValue("@ImagePath", imagePath?.Trim() ?? string.Empty);
        cmd.Parameters.AddWithValue("@DailyPrice", dailyPrice);
        cmd.Parameters.AddWithValue("@IsActive", isActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@IsInMaintenance", isInMaintenance ? 1 : 0);
        cmd.Parameters.AddWithValue("@Id", vehicleId);
        cmd.ExecuteNonQuery();

        return new ServiceResult(true, "Araç bilgileri güncellendi.");
    }

    public ServiceResult DeleteVehicle(int vehicleId)
    {
        using var conn = _db.CreateConnection();

        using (var checkRentals = conn.CreateCommand())
        {
            checkRentals.CommandText = "SELECT COUNT(*) FROM Rentals WHERE VehicleId = @VehicleId;";
            checkRentals.Parameters.AddWithValue("@VehicleId", vehicleId);
            if (Convert.ToInt32(checkRentals.ExecuteScalar()) > 0)
                return new ServiceResult(false, "Kiralama geçmişi bulunan araç silinemez; pasife alabilirsiniz.");
        }

        using var delCmd = conn.CreateCommand();
        delCmd.CommandText = "DELETE FROM Vehicles WHERE Id = @Id;";
        delCmd.Parameters.AddWithValue("@Id", vehicleId);
        delCmd.ExecuteNonQuery();

        return new ServiceResult(true, "Araç sistemden silindi.");
    }

    public List<User> GetAllUsers()
    {
        var list = new List<User>();
        using var conn = _db.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, FullName, Email, Password, Phone, Role FROM Users ORDER BY Id;";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new User
            {
                Id = reader.GetInt32(0),
                FullName = reader.GetString(1),
                Email = reader.GetString(2),
                Password = reader.GetString(3),
                Phone = reader.GetString(4),
                Role = reader.GetString(5)
            });
        }

        return list;
    }

    public ServiceResult CreateUserWithRole(string fullName, string email, string password, string phone, string role)
    {
        var check = ValidateRegistration(fullName, email, password, phone);
        if (!check.Success)
            return check;

        if (role != UserRoles.Customer && role != UserRoles.Staff && role != UserRoles.Admin)
            return new ServiceResult(false, "Geçersiz kullanıcı rolü.");

        using var conn = _db.CreateConnection();

        using (var existsCmd = conn.CreateCommand())
        {
            existsCmd.CommandText = "SELECT COUNT(*) FROM Users WHERE LOWER(Email) = LOWER(@Email);";
            existsCmd.Parameters.AddWithValue("@Email", email.Trim());
            if (Convert.ToInt32(existsCmd.ExecuteScalar()) > 0)
                return new ServiceResult(false, "Bu e-posta adresi zaten kayıtlı.");
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
        INSERT INTO Users (FullName, Email, Password, Phone, Role)
        VALUES (@FullName, @Email, @Password, @Phone, @Role);";
        cmd.Parameters.AddWithValue("@FullName", fullName.Trim());
        cmd.Parameters.AddWithValue("@Email", email.Trim());
        cmd.Parameters.AddWithValue("@Password", password);
        cmd.Parameters.AddWithValue("@Phone", phone.Trim());
        cmd.Parameters.AddWithValue("@Role", role);
        cmd.ExecuteNonQuery();

        return new ServiceResult(true, $"Kullanıcı ({role}) başarıyla eklendi.");
    }

    public ServiceResult UpdateUserRole(int userId, string newRole)
    {
        if (newRole != UserRoles.Customer && newRole != UserRoles.Staff && newRole != UserRoles.Admin)
            return new ServiceResult(false, "Geçersiz rol seçimi.");

        using var conn = _db.CreateConnection();

        if (newRole != UserRoles.Admin)
        {
            using var currentCmd = conn.CreateCommand();
            currentCmd.CommandText = "SELECT Role FROM Users WHERE Id = @Id;";
            currentCmd.Parameters.AddWithValue("@Id", userId);
            var currentRole = currentCmd.ExecuteScalar()?.ToString();

            if (currentRole == UserRoles.Admin)
            {
                using var adminCountCmd = conn.CreateCommand();
                adminCountCmd.CommandText = "SELECT COUNT(*) FROM Users WHERE Role = @AdminRole;";
                adminCountCmd.Parameters.AddWithValue("@AdminRole", UserRoles.Admin);
                if (Convert.ToInt32(adminCountCmd.ExecuteScalar()) <= 1)
                    return new ServiceResult(false, "Sistemde en az bir yönetici kalmalıdır.");
            }
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Users SET Role = @Role WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Role", newRole);
        cmd.Parameters.AddWithValue("@Id", userId);
        cmd.ExecuteNonQuery();

        return new ServiceResult(true, $"Kullanıcı rolü '{newRole}' olarak güncellendi.");
    }

    public ServiceResult DeleteUser(int userId, int? actingUserId = null)
    {
        if (actingUserId.HasValue && actingUserId.Value == userId)
            return new ServiceResult(false, "Oturum açtığınız kendi hesabınızı silemezsiniz.");

        using var conn = _db.CreateConnection();

        using (var roleCmd = conn.CreateCommand())
        {
            roleCmd.CommandText = "SELECT Role FROM Users WHERE Id = @Id;";
            roleCmd.Parameters.AddWithValue("@Id", userId);
            var targetRole = roleCmd.ExecuteScalar()?.ToString();
            if (targetRole == null)
                return new ServiceResult(false, "Kullanıcı bulunamadı.");

            if (targetRole == UserRoles.Admin)
            {
                using var adminCountCmd = conn.CreateCommand();
                adminCountCmd.CommandText = "SELECT COUNT(*) FROM Users WHERE Role = @AdminRole;";
                adminCountCmd.Parameters.AddWithValue("@AdminRole", UserRoles.Admin);
                if (Convert.ToInt32(adminCountCmd.ExecuteScalar()) <= 1)
                    return new ServiceResult(false, "Sistemdeki son yönetici hesabı silinemez.");
            }
        }

        using (var rentalCheck = conn.CreateCommand())
        {
            rentalCheck.CommandText = "SELECT COUNT(*) FROM Rentals WHERE CustomerId = @UserId;";
            rentalCheck.Parameters.AddWithValue("@UserId", userId);
            if (Convert.ToInt32(rentalCheck.ExecuteScalar()) > 0)
                return new ServiceResult(false, "Kiralama kaydı bulunan kullanıcı silinemez.");
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Users WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", userId);
        cmd.ExecuteNonQuery();

        return new ServiceResult(true, "Kullanıcı kaydı silindi.");
    }

    public AdminDashboardStats GetAdminStats()
    {
        using var conn = _db.CreateConnection();

        int totalVehicles = 0, activeVehicles = 0, maintenanceVehicles = 0;
        using (var vCmd = conn.CreateCommand())
        {
            vCmd.CommandText = @"
            SELECT
                COUNT(*),
                SUM(CASE WHEN IsActive = 1 AND IsInMaintenance = 0 THEN 1 ELSE 0 END),
                SUM(CASE WHEN IsInMaintenance = 1 THEN 1 ELSE 0 END)
            FROM Vehicles;";
            using var r = vCmd.ExecuteReader();
            if (r.Read())
            {
                totalVehicles = r.IsDBNull(0) ? 0 : r.GetInt32(0);
                activeVehicles = r.IsDBNull(1) ? 0 : r.GetInt32(1);
                maintenanceVehicles = r.IsDBNull(2) ? 0 : r.GetInt32(2);
            }
        }

        int pendingRentals = 0, activeRentals = 0;
        decimal completedRevenue = 0;
        using (var rCmd = conn.CreateCommand())
        {
            rCmd.CommandText = "SELECT Status, TotalPrice FROM Rentals;";
            using var r = rCmd.ExecuteReader();
            while (r.Read())
            {
                var norm = NormalizeStatus(r.IsDBNull(0) ? null : r.GetString(0));
                var price = r.IsDBNull(1) ? 0m : Convert.ToDecimal(r.GetValue(1));

                if (norm == "beklemede")
                    pendingRentals++;
                else if (norm is "onaylandi" or "kiralandi")
                    activeRentals++;
                else if (norm == "iade edildi")
                    completedRevenue += price;
            }
        }

        return new AdminDashboardStats(
            totalVehicles,
            activeVehicles,
            maintenanceVehicles,
            pendingRentals,
            activeRentals,
            completedRevenue);
    }

    public (int DailyCount, int WeeklyCount, int MonthlyCount, List<string> TopVehicles, List<string> TopCategories, List<string> OverdueList) GetReportsData()
    {
        var allRentals = GetAllRentalsForStaff();
        var vehiclesById = GetVehicles().ToDictionary(v => v.Id, v => v.Category);
        var today = DateTime.Today;
        var weekStart = today.AddDays(-7);
        var monthStart = today.AddDays(-30);

        var validRentals = allRentals
            .Where(r =>
            {
                var norm = NormalizeStatus(r.Status);
                return norm != "iptal edildi" && norm != "reddedildi";
            })
            .ToList();

        int daily = validRentals.Count(r => r.CreatedAt.Date == today);
        int weekly = validRentals.Count(r => r.CreatedAt.Date >= weekStart);
        int monthly = validRentals.Count(r => r.CreatedAt.Date >= monthStart);

        var topVehicles = validRentals
            .GroupBy(r => r.VehicleSummary)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => $"{g.Key} ({g.Count()} kiralama)")
            .ToList();

        var topCategories = validRentals
            .GroupBy(r => vehiclesById.TryGetValue(r.VehicleId, out var cat) && !string.IsNullOrWhiteSpace(cat) ? cat : "Diğer")
            .OrderByDescending(g => g.Count())
            .Select(g => $"{g.Key} ({g.Count()} kiralama)")
            .ToList();

        var overdueList = allRentals
            .Where(r => r.IsOverdue)
            .Select(r => $"#{r.Id} - {r.VehicleSummary} - Müşteri: {r.CustomerName} (İade: {r.EndDate:dd.MM.yyyy})")
            .ToList();

        return (daily, weekly, monthly, topVehicles, topCategories, overdueList);
    }

    private static Rental MapRental(SqliteDataReader reader)
    {
        return new Rental
        {
            Id = reader.GetInt32(0),
            CustomerId = reader.GetInt32(1),
            VehicleId = reader.GetInt32(2),
            StartDate = DateTime.Parse(reader.GetString(3)),
            EndDate = DateTime.Parse(reader.GetString(4)),
            RentalDays = reader.GetInt32(5),
            DailyPriceSnapshot = reader.GetDecimal(6),
            TotalPrice = reader.GetDecimal(7),
            Status = reader.GetString(8),
            CreatedAt = DateTime.Parse(reader.GetString(9)),
            DeliveryDate = reader.IsDBNull(10) ? null : DateTime.Parse(reader.GetString(10)),
            DeliveryMileage = reader.IsDBNull(11) ? null : reader.GetInt32(11),
            DeliveryDamage = reader.IsDBNull(12) ? null : reader.GetString(12),
            ReturnDate = reader.IsDBNull(13) ? null : DateTime.Parse(reader.GetString(13)),
            ReturnMileage = reader.IsDBNull(14) ? null : reader.GetInt32(14),
            ReturnDamage = reader.IsDBNull(15) ? null : reader.GetString(15),
            CustomerName = reader.GetString(16),
            VehicleSummary = reader.GetString(17),
            PickupLocation = reader.IsDBNull(18) ? "Merkez Ofis" : reader.GetString(18),
            DropoffLocation = reader.IsDBNull(19) ? "Merkez Ofis" : reader.GetString(19),
            PickupTime = reader.IsDBNull(20) ? "10:00" : reader.GetString(20),
            DropoffTime = reader.IsDBNull(21) ? "10:00" : reader.GetString(21),
            CustomerPhone = reader.IsDBNull(22) ? string.Empty : reader.GetString(22),
            CustomerEmail = reader.IsDBNull(23) ? string.Empty : reader.GetString(23)
        };
    }
}
