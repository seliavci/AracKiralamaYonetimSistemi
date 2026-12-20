using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralamaYonetimSistemi.ViewModels;

public partial class AdminViewModel : ViewModelBase
{
    private readonly User _currentUser;
    private readonly RentalService _rentalService;
    private List<User> _allUsers = new();

    public AdminViewModel(User currentUser, RentalService rentalService)
    {
        _currentUser = currentUser;
        _rentalService = rentalService;

        Categories = new ObservableCollection<string> { "Sedan", "Hatchback", "SUV" };
        FuelTypes = new ObservableCollection<string> { "Benzin", "Dizel", "Hibrit" };
        Transmissions = new ObservableCollection<string> { "Otomatik", "Manuel" };
        Roles = new ObservableCollection<string> { UserRoles.Customer, UserRoles.Staff, UserRoles.Admin };
        UserRoleFilterOptions = new ObservableCollection<string> { "Tümü", UserRoles.Customer, UserRoles.Staff, UserRoles.Admin };

        SelectedCategory = "Sedan";
        SelectedFuelType = "Benzin";
        SelectedTransmission = "Otomatik";
        NewUserRole = UserRoles.Staff;
        AssignedRole = UserRoles.Staff;
        SelectedUserRoleFilter = "Tümü";

        RefreshAll();
    }

    public ObservableCollection<string> Categories { get; }
    public ObservableCollection<string> FuelTypes { get; }
    public ObservableCollection<string> Transmissions { get; }
    public ObservableCollection<string> Roles { get; }
    public ObservableCollection<string> UserRoleFilterOptions { get; }

    public ObservableCollection<Vehicle> Vehicles { get; } = new();
    public ObservableCollection<User> Users { get; } = new();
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
    [ObservableProperty] private string _selectedUserRoleFilter = "Tümü";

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
    [ObservableProperty] private bool _isError;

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

    partial void OnSelectedUserRoleFilterChanged(string value)
    {
        ApplyUserFilter();
    }

    private void ApplyUserFilter()
    {
        var selectedId = SelectedUser?.Id;
        IEnumerable<User> filtered = _allUsers;

        if (!string.IsNullOrWhiteSpace(SelectedUserRoleFilter) && SelectedUserRoleFilter != "Tümü")
            filtered = filtered.Where(u => u.Role == SelectedUserRoleFilter);

        Users.Clear();
        foreach (var u in filtered)
            Users.Add(u);

        if (selectedId.HasValue)
            SelectedUser = Users.FirstOrDefault(u => u.Id == selectedId.Value);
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

        _allUsers = _rentalService.GetAllUsers();
        ApplyUserFilter();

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
            SetFeedback(true, err);
            return;
        }

        var result = _rentalService.AddVehicle(
            Plate, Brand, Model, year, SelectedCategory, SelectedFuelType, SelectedTransmission,
            mileage, price, IsActive, IsInMaintenance, ImagePath);

        SetFeedback(!result.Success, result.Message);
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
            SetFeedback(true, "Lütfen güncellenecek bir araç seçiniz.");
            return;
        }

        if (!TryParseVehicleFields(out var year, out var mileage, out var price, out var err))
        {
            SetFeedback(true, err);
            return;
        }

        var result = _rentalService.UpdateVehicle(
            SelectedVehicle.Id, Plate, Brand, Model, year, SelectedCategory, SelectedFuelType, SelectedTransmission,
            mileage, price, IsActive, IsInMaintenance, ImagePath);

        SetFeedback(!result.Success, result.Message);
        if (result.Success)
            RefreshAll();
    }

    [RelayCommand]
    private void DeleteSelectedVehicle()
    {
        if (SelectedVehicle == null)
        {
            SetFeedback(true, "Lütfen silinecek bir araç seçiniz.");
            return;
        }

        var result = _rentalService.DeleteVehicle(SelectedVehicle.Id);
        SetFeedback(!result.Success, result.Message);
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

        SetFeedback(!result.Success, result.Message);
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
            SetFeedback(true, "Lütfen rol atanacak kullanıcıyı seçiniz.");
            return;
        }

        var result = _rentalService.UpdateUserRole(SelectedUser.Id, AssignedRole);
        SetFeedback(!result.Success, result.Message);
        if (result.Success)
            RefreshAll();
    }

    [RelayCommand]
    private void RemoveUser()
    {
        if (SelectedUser == null)
        {
            SetFeedback(true, "Lütfen silinecek kullanıcıyı seçiniz.");
            return;
        }

        var result = _rentalService.DeleteUser(SelectedUser.Id, _currentUser.Id);
        SetFeedback(!result.Success, result.Message);
        if (result.Success)
        {
            SelectedUser = null;
            RefreshAll();
        }
    }

    private void SetFeedback(bool isError, string message)
    {
        IsError = isError;
        FeedbackMessage = message;
    }

    private bool TryParseVehicleFields(out int year, out int mileage, out decimal price, out string error)
    {
        year = 0;
        mileage = 0;
        price = 0;
        error = string.Empty;

        if (!int.TryParse(ModelYearText.Trim(), out year))
        {
            error = "Model yılı geçerli bir sayı olmalıdır.";
            return false;
        }

        if (!int.TryParse(MileageText.Trim(), out mileage))
        {
            error = "Kilometre geçerli bir sayı olmalıdır.";
            return false;
        }

        var normalizedPrice = DailyPriceText.Trim().Replace(',', '.');
        if (!decimal.TryParse(normalizedPrice, NumberStyles.Any, CultureInfo.InvariantCulture, out price))
        {
            error = "Günlük ücret geçerli bir tutar olmalıdır.";
            return false;
        }

        return true;
    }
}
