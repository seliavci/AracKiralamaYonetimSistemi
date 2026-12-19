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
    private readonly User _currentUser;
    private readonly RentalService _rentalService;
    private List<Rental> _allRentals = new();

    public StaffViewModel(User currentUser, RentalService rentalService)
    {
        _currentUser = currentUser;
        _rentalService = rentalService;

        StatusFilterOptions = new ObservableCollection<string>
        {
            "Tümü",
            RentalStatuses.Pending,
            RentalStatuses.Approved,
            RentalStatuses.Rented,
            RentalStatuses.Returned,
            "Gecikmiş"
        };
        SelectedStatusFilter = "Tümü";

        LoadRentals();
    }

    public ObservableCollection<string> StatusFilterOptions { get; }
    public ObservableCollection<Rental> Rentals { get; } = new();

    [ObservableProperty] private string _selectedStatusFilter = "Tümü";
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

    partial void OnSelectedStatusFilterChanged(string value)
    {
        ApplyFilter();
    }

    partial void OnSelectedRentalChanged(Rental? value)
    {
        if (value == null)
        {
            MileageInput = string.Empty;
            DamageInput = string.Empty;
            return;
        }

        if (value.Status == RentalStatuses.Approved && value.DeliveryMileage.HasValue)
            MileageInput = value.DeliveryMileage.Value.ToString();
        else if (value.Status == RentalStatuses.Rented && value.ReturnMileage.HasValue)
            MileageInput = value.ReturnMileage.Value.ToString();
        else if (value.Status == RentalStatuses.Rented && value.DeliveryMileage.HasValue)
            MileageInput = value.DeliveryMileage.Value.ToString();
        else
            MileageInput = string.Empty;

        DamageInput = value.Status == RentalStatuses.Rented
            ? (value.ReturnDamage ?? string.Empty)
            : (value.DeliveryDamage ?? string.Empty);
    }

    [RelayCommand]
    public void LoadRentals()
    {
        var selectedId = SelectedRental?.Id;
        _allRentals = _rentalService.GetAllRentalsForStaff();

        var today = DateTime.Today;
        DeliveredTodayCount = _allRentals.Count(r => r.DeliveryDate.HasValue && r.DeliveryDate.Value.Date == today);
        ReturnedTodayCount = _allRentals.Count(r => r.ReturnDate.HasValue && r.ReturnDate.Value.Date == today);
        PendingDeliveryCount = _allRentals.Count(r => r.Status == RentalStatuses.Approved);
        OverdueCount = _allRentals.Count(r => r.IsOverdue);

        ApplyFilter(selectedId);
    }

    private void ApplyFilter(int? preferredSelectedId = null)
    {
        IEnumerable<Rental> filtered = _allRentals;

        if (!string.IsNullOrWhiteSpace(SelectedStatusFilter) && SelectedStatusFilter != "Tümü")
        {
            if (SelectedStatusFilter == "Gecikmiş")
                filtered = filtered.Where(r => r.IsOverdue);
            else
                filtered = filtered.Where(r => r.Status == SelectedStatusFilter);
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
    }

    [RelayCommand]
    private void ApproveSelected()
    {
        if (SelectedRental == null)
        {
            SetFeedback(true, "Lutfen bir kiralama kaydi seciniz.");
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
            SetFeedback(true, "Lutfen bir kiralama kaydi seciniz.");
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
            SetFeedback(true, "Lutfen teslim edilecek kaydi seciniz.");
            return;
        }

        if (!int.TryParse(MileageInput.Trim(), out var mileage) || mileage < 0)
        {
            SetFeedback(true, "Gecerli bir teslim kilometresi giriniz.");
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
            SetFeedback(true, "Lutfen iade alinacak kaydi seciniz.");
            return;
        }

        if (!int.TryParse(MileageInput.Trim(), out var mileage) || mileage < 0)
        {
            SetFeedback(true, "Gecerli bir iade kilometresi giriniz.");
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