using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralamaYonetimSistemi.ViewModels;

public partial class CustomerViewModel : ViewModelBase
{
    private readonly User _currentUser;
    private readonly RentalService _rentalService;

    public CustomerViewModel(User currentUser, RentalService rentalService)
    {
        _currentUser = currentUser;
        _rentalService = rentalService;

        Categories = new ObservableCollection<string> { "Tümü", "Sedan", "Hatchback", "SUV" };
        FuelTypes = new ObservableCollection<string> { "Tümü", "Benzin", "Dizel", "Hibrit" };
        Transmissions = new ObservableCollection<string> { "Tümü", "Otomatik", "Manuel" };
        Locations = new ObservableCollection<string>
        {
            "Merkez Ofis",
            "Havalimanı Terminali",
            "Otogar Şubesi",
            "Şehir Merkezi Noktası"
        };
        TimeSlots = new ObservableCollection<string>
        {
            "09:00", "10:00", "12:00", "14:00", "16:00", "18:00"
        };

        SelectedCategory = "Tümü";
        SelectedFuelType = "Tümü";
        SelectedTransmission = "Tümü";
        PickupLocation = "Merkez Ofis";
        DropoffLocation = "Merkez Ofis";
        PickupTime = "10:00";
        DropoffTime = "10:00";

        StartDate = DateTimeOffset.Now.Date.AddDays(1);
        EndDate = DateTimeOffset.Now.Date.AddDays(3);

        LoadVehicles();
        LoadMyRentals();
        RecalculatePrice();
    }

    public ObservableCollection<string> Categories { get; }
    public ObservableCollection<string> FuelTypes { get; }
    public ObservableCollection<string> Transmissions { get; }
    public ObservableCollection<string> Locations { get; }
    public ObservableCollection<string> TimeSlots { get; }

    public ObservableCollection<Vehicle> Vehicles { get; } = new();
    public ObservableCollection<Rental> MyRentals { get; } = new();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedCategory = "Tümü";

    [ObservableProperty]
    private string _selectedFuelType = "Tümü";

    [ObservableProperty]
    private string _selectedTransmission = "Tümü";

    [ObservableProperty]
    private string _maxPriceText = string.Empty;

    [ObservableProperty]
    private bool _onlyAvailable = true;

    [ObservableProperty]
    private string _pickupLocation = "Merkez Ofis";

    [ObservableProperty]
    private string _dropoffLocation = "Merkez Ofis";

    [ObservableProperty]
    private bool _differentDropoffLocation;

    [ObservableProperty]
    private string _pickupTime = "10:00";

    [ObservableProperty]
    private string _dropoffTime = "10:00";

    [ObservableProperty]
    private Vehicle? _selectedVehicle;

    [ObservableProperty]
    private Rental? _selectedRental;

    [ObservableProperty]
    private DateTimeOffset? _startDate;

    [ObservableProperty]
    private DateTimeOffset? _endDate;

    [ObservableProperty]
    private int _calculatedDays;

    [ObservableProperty]
    private decimal _calculatedTotalPrice;

    [ObservableProperty]
    private string _feedbackMessage = string.Empty;

    [ObservableProperty]
    private bool _isError;

    partial void OnSelectedVehicleChanged(Vehicle? value) => RecalculatePrice();
    partial void OnStartDateChanged(DateTimeOffset? value) => RecalculatePrice();
    partial void OnEndDateChanged(DateTimeOffset? value) => RecalculatePrice();

    partial void OnDifferentDropoffLocationChanged(bool value)
    {
        if (!value)
            DropoffLocation = PickupLocation;
    }

    partial void OnPickupLocationChanged(string value)
    {
        if (!DifferentDropoffLocation)
            DropoffLocation = value;
    }

    private void RecalculatePrice()
    {
        if (SelectedVehicle == null || StartDate == null || EndDate == null)
        {
            CalculatedDays = 0;
            CalculatedTotalPrice = 0;
            return;
        }

        var days = (EndDate.Value.Date - StartDate.Value.Date).Days;
        if (days <= 0)
        {
            CalculatedDays = 0;
            CalculatedTotalPrice = 0;
            return;
        }

        CalculatedDays = days;
        CalculatedTotalPrice = days * SelectedVehicle.DailyPrice;
    }

    [RelayCommand]
    public void LoadVehicles()
    {
        decimal? maxPrice = null;
        var rawPrice = (MaxPriceText ?? string.Empty).Trim().Replace(',', '.');
        if (!string.IsNullOrEmpty(rawPrice))
        {
            if (decimal.TryParse(rawPrice, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) && parsed > 0)
            {
                maxPrice = parsed;
            }
            else
            {
                IsError = true;
                FeedbackMessage = "Maksimum günlük ücret pozitif bir sayı olmalıdır.";
                return;
            }
        }

        var items = _rentalService.GetVehicles(
            SearchText,
            SelectedCategory,
            SelectedFuelType,
            SelectedTransmission,
            maxPrice,
            OnlyAvailable);

        var previousSelectedId = SelectedVehicle?.Id;

        Vehicles.Clear();
        foreach (var v in items)
            Vehicles.Add(v);

        if (previousSelectedId.HasValue)
            SelectedVehicle = Vehicles.FirstOrDefault(v => v.Id == previousSelectedId.Value) ?? Vehicles.FirstOrDefault();
        else
            SelectedVehicle = Vehicles.FirstOrDefault();

        RecalculatePrice();
    }

    [RelayCommand]
    public void ResetFilters()
    {
        SearchText = string.Empty;
        SelectedCategory = "Tümü";
        SelectedFuelType = "Tümü";
        SelectedTransmission = "Tümü";
        MaxPriceText = string.Empty;
        OnlyAvailable = false;
        IsError = false;
        FeedbackMessage = string.Empty;
        LoadVehicles();
    }

    [RelayCommand]
    public void LoadMyRentals()
    {
        var previousRentalId = SelectedRental?.Id;
        var rentals = _rentalService.GetCustomerRentals(_currentUser.Id);
        MyRentals.Clear();
        foreach (var r in rentals)
            MyRentals.Add(r);

        SelectedRental = previousRentalId.HasValue
            ? MyRentals.FirstOrDefault(r => r.Id == previousRentalId.Value)
            : MyRentals.FirstOrDefault();
    }

    [RelayCommand]
    private void CreateRequest()
    {
        if (SelectedVehicle == null)
        {
            IsError = true;
            FeedbackMessage = "Lütfen önce bir araç seçiniz.";
            return;
        }

        if (StartDate == null || EndDate == null)
        {
            IsError = true;
            FeedbackMessage = "Lütfen alış ve bırakış tarihlerini seçiniz.";
            return;
        }

        var dateCheck = _rentalService.ValidateRentalDates(StartDate.Value.DateTime, EndDate.Value.DateTime);
        if (!dateCheck.Success)
        {
            IsError = true;
            FeedbackMessage = dateCheck.Message;
            return;
        }

        var effectiveDropoff = DifferentDropoffLocation ? DropoffLocation : PickupLocation;
        var result = _rentalService.CreateRentalRequest(
            _currentUser.Id,
            SelectedVehicle.Id,
            StartDate.Value.DateTime,
            EndDate.Value.DateTime);

        IsError = !result.Success;
        FeedbackMessage = result.Success
            ? $"{result.Message} | Alış: {PickupLocation} ({PickupTime}) → Bırakış: {effectiveDropoff} ({DropoffTime})"
            : result.Message;

        if (result.Success)
        {
            LoadMyRentals();
            LoadVehicles();
        }
    }

    [RelayCommand]
    private void CancelRental()
    {
        if (SelectedRental == null)
        {
            IsError = true;
            FeedbackMessage = "Lütfen iptal etmek istediğiniz talebi seçiniz.";
            return;
        }

        var result = _rentalService.CancelPendingRental(SelectedRental.Id, _currentUser.Id);
        IsError = !result.Success;
        FeedbackMessage = result.Message;

        if (result.Success)
            LoadMyRentals();
    }
}