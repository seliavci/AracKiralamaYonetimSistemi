using AracKiralamaYonetimSistemi.Data;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralamaYonetimSistemi.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly DatabaseService _db;
    private readonly RentalService _rentalService;

    public MainViewModel()
    {
        _db = new DatabaseService();
        _db.Initialize();
        _rentalService = new RentalService(_db);

        CurrentViewModel = new AuthViewModel(_rentalService, OnUserLoggedIn);
    }

    [ObservableProperty]
    private object? _currentViewModel;

    [ObservableProperty]
    private User? _currentUser;

    [ObservableProperty]
    private string _roleBannerText = "Giriş bekleniyor";

    private void OnUserLoggedIn(User user)
    {
        if (user.Role == UserRoles.Customer)
        {
            CurrentUser = user;
            RoleBannerText = $"{user.FullName} / Müşteri";
            CurrentViewModel = new CustomerViewModel(user, _rentalService);
        }
        else if (user.Role == UserRoles.Staff)
        {
            CurrentUser = user;
            RoleBannerText = $"{user.FullName} / Personel";
            CurrentViewModel = new StaffViewModel(user, _rentalService);
        }
        else if (user.Role == UserRoles.Admin)
        {
            CurrentUser = user;
            RoleBannerText = $"{user.FullName} / Yönetici";
            CurrentViewModel = new AdminViewModel(user, _rentalService);
        }
        else
        {
            Logout();
        }
    }

    [RelayCommand]
    private void Logout()
    {
        CurrentUser = null;
        RoleBannerText = "Giriş bekleniyor";
        CurrentViewModel = new AuthViewModel(_rentalService, OnUserLoggedIn);
    }
}
