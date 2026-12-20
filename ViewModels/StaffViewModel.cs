using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralamaYonetimSistemi.ViewModels;

public partial class StaffViewModel : ViewModelBase
{
    public const string FilterAll = "Tümü";
    public const string FilterDeliveredToday = "Bugün Teslim Edilenler";
    public const string FilterReturnedToday = "Bugün İade Alınanlar";
    public const string FilterPendingDelivery = "Teslim Bekleyenler";
    public const string FilterOverdue = "İadesi Gecikenler";

    private readonly User _currentUser;
    private readonly RentalService _rentalService;
    private List<Rental> _allRentals = new();

    public StaffViewModel(User currentUser, RentalService rentalService)
    {
        _currentUser = currentUser;
        _rentalService = rentalService;

        StatusFilterOptions = new ObservableCollection<string>
        {
            FilterAll,
            FilterDeliveredToday,
            FilterReturnedToday,
            FilterPendingDelivery,
            FilterOverdue,
            RentalStatuses.Pending,
            RentalStatuses.Approved,
            RentalStatuses.Rented,
            RentalStatuses.Returned,
            RentalStatuses.Rejected,
            RentalStatuses.Cancelled
        };
        SelectedStatusFilter = FilterAll;

        LoadRentals();
    }

    public ObservableCollection<string> StatusFilterOptions { get; }
    public ObservableCollection<Rental> Rentals { get; } = new();

    [ObservableProperty] private string _selectedStatusFilter = FilterAll;
    [ObservableProperty] private Rental? _selectedRental;
    [ObservableProperty] private string _mileageInput = string.Empty;
    [ObservableProperty] private string _damageInput = string.Empty;
    [ObservableProperty] private string _feedbackMessage = string.Empty;
    [ObservableProperty] private bool _isError;

    // Gunluk Islem Ozeti
    [ObservableProperty] private int _deliveredTodayCount;
    [ObservableProperty] private int _returnedTodayCount;
    [ObservableProperty] private int _pendingDeliveryCount;
    [ObservableProperty] private int _overdueCount;

    public bool CanApproveOrReject => SelectedRental?.CanApproveOrReject == true;
    public bool CanDeliverSelected => SelectedRental?.CanDeliver == true;
    public bool CanReturnSelected => SelectedRental?.CanReturn == true;

    partial void OnSelectedStatusFilterChanged(string value)
    {
        ApplyFilter();
    }

    partial void OnSelectedRentalChanged(Rental? value)
    {
        OnPropertyChanged(nameof(CanApproveOrReject));
        OnPropertyChanged(nameof(CanDeliverSelected));
        OnPropertyChanged(nameof(CanReturnSelected));

        if (value == null)
        {
            MileageInput = string.Empty;
            DamageInput = string.Empty;
            return;
        }

        if (value.IsApproved)
        {
            if (value.DeliveryMileage.HasValue)
                MileageInput = value.DeliveryMileage.Value.ToString();
            else
                MileageInput = _rentalService.GetVehicleMileage(value.VehicleId)?.ToString() ?? string.Empty;
        }
        else if (value.IsRented && value.ReturnMileage.HasValue)
            MileageInput = value.ReturnMileage.Value.ToString();
        else if (value.IsRented && value.DeliveryMileage.HasValue)
            MileageInput = value.DeliveryMileage.Value.ToString();
        else
            MileageInput = string.Empty;

        DamageInput = value.IsRented
            ? (value.ReturnDamage ?? string.Empty)
            : (value.DeliveryDamage ?? string.Empty);
    }

    [RelayCommand]
    private void ApplyQuickFilter(string filterName)
    {
        if (!string.IsNullOrWhiteSpace(filterName))
            SelectedStatusFilter = filterName;
    }

    [RelayCommand]
    public void LoadRentals()
    {
        var selectedId = SelectedRental?.Id;
        _allRentals = _rentalService.GetAllRentalsForStaff();

        var today = DateTime.Today;
        DeliveredTodayCount = _allRentals.Count(r => r.DeliveryDate.HasValue && r.DeliveryDate.Value.Date == today);
        ReturnedTodayCount = _allRentals.Count(r => r.ReturnDate.HasValue && r.ReturnDate.Value.Date == today);
        PendingDeliveryCount = _allRentals.Count(r => r.IsApproved);
        OverdueCount = _allRentals.Count(r => r.IsOverdue);

        ApplyFilter(selectedId);
    }

    private void ApplyFilter(int? preferredSelectedId = null)
    {
        var today = DateTime.Today;
        IEnumerable<Rental> filtered = _allRentals;

        if (!string.IsNullOrWhiteSpace(SelectedStatusFilter) && SelectedStatusFilter != FilterAll)
        {
            filtered = SelectedStatusFilter switch
            {
                FilterDeliveredToday => filtered.Where(r => r.DeliveryDate.HasValue && r.DeliveryDate.Value.Date == today),
                FilterReturnedToday => filtered.Where(r => r.ReturnDate.HasValue && r.ReturnDate.Value.Date == today),
                FilterPendingDelivery => filtered.Where(r => r.IsApproved),
                FilterOverdue => filtered.Where(r => r.IsOverdue),
                _ => filtered.Where(r => r.NormalizedStatus == RentalStatuses.Normalize(SelectedStatusFilter))
            };
        }

        Rentals.Clear();
        foreach (var item in filtered)
            Rentals.Add(item);

        if (preferredSelectedId.HasValue)
        {
            SelectedRental = Rentals.FirstOrDefault(r => r.Id == preferredSelectedId.Value);
        }
        else if (SelectedRental != null && !Rentals.Contains(SelectedRental))
        {
            SelectedRental = null;
        }

        OnPropertyChanged(nameof(CanApproveOrReject));
        OnPropertyChanged(nameof(CanDeliverSelected));
        OnPropertyChanged(nameof(CanReturnSelected));
    }

    [RelayCommand]
    private void ApproveSelected()
    {
        if (SelectedRental == null)
        {
            SetFeedback(true, "Lütfen bir kiralama kaydı seçiniz.");
            return;
        }

        var result = _rentalService.ApproveRental(SelectedRental.Id);
        SetFeedback(!result.Success, result.Message);
        if (result.Success) LoadRentals();
    }

    [RelayCommand]
    private void RejectSelected()
    {
        if (SelectedRental == null)
        {
            SetFeedback(true, "Lütfen bir kiralama kaydı seçiniz.");
            return;
        }

        var result = _rentalService.RejectRental(SelectedRental.Id);
        SetFeedback(!result.Success, result.Message);
        if (result.Success) LoadRentals();
    }

    [RelayCommand]
    private void DeliverSelected()
    {
        if (SelectedRental == null)
        {
            SetFeedback(true, "Lütfen teslim edilecek kaydı seçiniz.");
            return;
        }

        if (!int.TryParse(MileageInput.Trim(), out var mileage) || mileage < 0)
        {
            SetFeedback(true, "Geçerli bir teslim kilometresi giriniz.");
            return;
        }

        var result = _rentalService.DeliverVehicle(SelectedRental.Id, mileage, DamageInput);
        SetFeedback(!result.Success, result.Message);
        if (result.Success) LoadRentals();
    }

    [RelayCommand]
    private void ReturnSelected()
    {
        if (SelectedRental == null)
        {
            SetFeedback(true, "Lütfen iade alınacak kaydı seçiniz.");
            return;
        }

        if (!int.TryParse(MileageInput.Trim(), out var mileage) || mileage < 0)
        {
            SetFeedback(true, "Geçerli bir iade kilometresi giriniz.");
            return;
        }

        var result = _rentalService.ReturnVehicle(SelectedRental.Id, mileage, DamageInput);
        SetFeedback(!result.Success, result.Message);
        if (result.Success) LoadRentals();
    }

    private void SetFeedback(bool isError, string message)
    {
        IsError = isError;
        FeedbackMessage = message;
    }
}
