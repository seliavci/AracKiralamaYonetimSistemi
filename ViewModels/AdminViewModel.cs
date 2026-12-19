using System.Collections.ObjectModel;
using System.Globalization;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralamaYonetimSistemi.ViewModels;

public partial class AdminViewModel : ViewModelBase
{
    private readonly RentalService _rentalService;

    public AdminViewModel(RentalService rentalService)
    {
        _rentalService = rentalService;

        Categories = new ObservableCollection<string> { "Sedan", "Hatchback", "SUV" };
        FuelTypes = new ObservableCollection<string> { "Benzin", "Dizel", "Hibrit" };
        Transmissions = new ObservableCollection<string> { "Otomatik", "Manuel" };
        Roles = new ObservableCollection<string> { UserRoles.Customer, UserRoles.Staff, UserRoles.Admin };

        SelectedCategory = "Sedan";
        SelectedFuelType = "Benzin";
        SelectedTransmission = "Otomatik";
        NewUserRole = UserRoles.Staff;
        AssignedRole = UserRoles.Staff;

        RefreshAll();
    }

    public ObservableCollection<string> Categories { get; }
    public ObservableCollection<string> FuelTypes { get; }
    public ObservableCollection<string> Transmissions { get; }
    public ObservableCollection<string> Roles { get; }

    public ObservableCollection<Vehicle> Vehicles { get; } = new();
    public ObservableCollection<User> Users { get; } = new();
    public ObservableCollection<Rental> Rentals { get; } = new();
    public ObservableCollection<string> TopVehiclesReport { get; } = new();
    public ObservableCollection<string> TopCategoriesReport { get; } = new();
    public ObservableCollection<string> OverdueReport { get; } = new();

    [ObservableProperty] private int _totalVehicles;
    [ObservableProperty] private int _availableVehicles;
    [ObservableProperty] private int _maintenanceVehicles;
    [ObservableProperty] private int _pendingRentals;
    [ObservableProperty] private int _activeRentals;
    [ObservableProperty] private decimal _completedRevenue;

    [ObservableProperty] private int _dailyRentalCount;
    [ObservableProperty] private int _weeklyRentalCount;
    [ObservableProperty] private int _monthlyRentalCount;

    [ObservableProperty] private Vehicle? _selectedVehicle;
    [ObservableProperty] private User? _selectedUser;

    [ObservableProperty] private string _plate = string.Empty;
    [ObservableProperty] private string _brand = string.Empty;
    [ObservableProperty] private string _model = string.Empty;
    [ObservableProperty] private string _modelYearText = "2024";
    [ObservableProperty] private string _selectedCategory = "Sedan";
    [ObservableProperty] private string _selectedFuelType = "Benzin";
    [ObservableProperty] private string _selectedTransmission = "Otomatik";
    [ObservableProperty] private string _mileageText = "0";
    [ObservableProperty] private string _imagePath = string.Empty;
    [ObservableProperty] private string _dailyPriceText = "1500";
    [ObservableProperty] private bool _isActive = true;
    [ObservableProperty] private bool _isInMaintenance;

    [ObservableProperty] private string _newUserFullName = string.Empty;
    [ObservableProperty] private string _newUserEmail = string.Empty;
    [ObservableProperty] private string _newUserPassword = string.Empty;
    [ObservableProperty] private string _newUserPhone = string.Empty;
    [ObservableProperty] private string _newUserRole = UserRoles.Staff;
    [ObservableProperty] private string _assignedRole = UserRoles.Staff;

    [ObservableProperty] private string _feedbackMessage = string.Empty;

    partial void OnSelectedVehicleChanged(Vehicle? value)
    {
        if (value == null) return;

        Plate = value.Plate;
        Brand = value.Brand;
        Model = value.Model;
        ModelYearText = value.ModelYear.ToString();
        SelectedCategory = value.Category;
        SelectedFuelType = value.FuelType;
        SelectedTransmission = value.Transmission;
        MileageText = value.Mileage.ToString();
        ImagePath = value.ImagePath;
        DailyPriceText = value.DailyPrice.ToString("0.##", CultureInfo.InvariantCulture);
        IsActive = value.IsActive;
        IsInMaintenance = value.IsInMaintenance;
    }

    partial void OnSelectedUserChanged(User? value)
    {
        if (value != null)
            AssignedRole = value.Role;
    }

    [RelayCommand]
    public void RefreshAll()
    {
        var stats = _rentalService.GetAdminStats();
        TotalVehicles = stats.TotalVehicles;
        AvailableVehicles = stats.ActiveVehicles;
        MaintenanceVehicles = stats.MaintenanceVehicles;
        PendingRentals = stats.PendingRentals;
        ActiveRentals = stats.ActiveRentals;
        CompletedRevenue = stats.CompletedRevenue;

        Vehicles.Clear();
        foreach (var v in _rentalService.GetVehicles())
            Vehicles.Add(v);

        Users.Clear();
        foreach (var u in _rentalService.GetAllUsers())
            Users.Add(u);

        Rentals.Clear();
        foreach (var r in _rentalService.GetAllRentalsForStaff())
            Rentals.Add(r);

        var reports = _rentalService.GetReportsData();
        DailyRentalCount = reports.DailyCount;
        WeeklyRentalCount = reports.WeeklyCount;
        MonthlyRentalCount = reports.MonthlyCount;

        TopVehiclesReport.Clear();
        foreach (var t in reports.TopVehicles)
            TopVehiclesReport.Add(t);

        TopCategoriesReport.Clear();
        foreach (var c in reports.TopCategories)
            TopCategoriesReport.Add(c);

        OverdueReport.Clear();
        foreach (var o in reports.OverdueList)
            OverdueReport.Add(o);
    }

    [RelayCommand]
    private void ClearForm()
    {
        SelectedVehicle = null;
        Plate = string.Empty;
        Brand = string.Empty;
        Model = string.Empty;
        ModelYearText = "2024";
        SelectedCategory = "Sedan";
        SelectedFuelType = "Benzin";
        SelectedTransmission = "Otomatik";
        MileageText = "0";
        ImagePath = string.Empty;
        DailyPriceText = "1500";
        IsActive = true;
        IsInMaintenance = false;
    }

    [RelayCommand]
    private void SaveNewVehicle()
    {
        if (!TryParseVehicleFields(out var year, out var mileage, out var price, out var err))
        {
            FeedbackMessage = err;
            return;
        }

        var result = _rentalService.AddVehicle(
            Plate, Brand, Model, year, SelectedCategory, SelectedFuelType, SelectedTransmission,
            mileage, price, IsActive, IsInMaintenance, ImagePath);

        FeedbackMessage = result.Message;
        if (result.Success)
        {
            ClearForm();
            RefreshAll();
        }
    }

    [RelayCommand]
    private void UpdateSelectedVehicle()
    {
        if (SelectedVehicle == null)
        {
            FeedbackMessage = "Lutfen guncellenecek bir arac seciniz.";
            return;
        }

        if (!TryParseVehicleFields(out var year, out var mileage, out var price, out var err))
        {
            FeedbackMessage = err;
            return;
        }

        var result = _rentalService.UpdateVehicle(
            SelectedVehicle.Id, Plate, Brand, Model, year, SelectedCategory, SelectedFuelType, SelectedTransmission,
            mileage, price, IsActive, IsInMaintenance, ImagePath);

        FeedbackMessage = result.Message;
        if (result.Success)
            RefreshAll();
    }

    [RelayCommand]
    private void DeleteSelectedVehicle()
    {
        if (SelectedVehicle == null)
        {
            FeedbackMessage = "Lutfen silinecek bir arac seciniz.";
            return;
        }

        var result = _rentalService.DeleteVehicle(SelectedVehicle.Id);
        FeedbackMessage = result.Message;
        if (result.Success)
        {
            ClearForm();
            RefreshAll();
        }
    }

    [RelayCommand]
    private void AddUser()
    {
        var result = _rentalService.CreateUserWithRole(
            NewUserFullName, NewUserEmail, NewUserPassword, NewUserPhone, NewUserRole);

        FeedbackMessage = result.Message;
        if (result.Success)
        {
            NewUserFullName = string.Empty;
            NewUserEmail = string.Empty;
            NewUserPassword = string.Empty;
            NewUserPhone = string.Empty;
            RefreshAll();
        }
    }

    [RelayCommand]
    private void ApplyRole()
    {
        if (SelectedUser == null)
        {
            FeedbackMessage = "Lutfen rol atanacak kullaniciyi seciniz.";
            return;
        }

        var result = _rentalService.UpdateUserRole(SelectedUser.Id, AssignedRole);
        FeedbackMessage = result.Message;
        if (result.Success)
            RefreshAll();
    }

    [RelayCommand]
    private void RemoveUser()
    {
        if (SelectedUser == null)
        {
            FeedbackMessage = "Lutfen silinecek kullaniciyi seciniz.";
            return;
        }

        var result = _rentalService.DeleteUser(SelectedUser.Id);
        FeedbackMessage = result.Message;
        if (result.Success)
        {
            SelectedUser = null;
            RefreshAll();
        }
    }

    private bool TryParseVehicleFields(out int year, out int mileage, out decimal price, out string error)
    {
        year = 0;
        mileage = 0;
        price = 0;
        error = string.Empty;

        if (!int.TryParse(ModelYearText.Trim(), out year))
        {
            error = "Model yili gecerli bir sayi olmalidir.";
            return false;
        }

        if (!int.TryParse(MileageText.Trim(), out mileage))
        {
            error = "Kilometre gecerli bir sayi olmalidir.";
            return false;
        }

        var normalizedPrice = DailyPriceText.Trim().Replace(',', '.');
        if (!decimal.TryParse(normalizedPrice, NumberStyles.Any, CultureInfo.InvariantCulture, out price))
        {
            error = "Gunluk ucret gecerli bir tutar olmalidir.";
            return false;
        }

        return true;
    }
}