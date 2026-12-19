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
    private string _roleBannerText = "Giris bekleniyor";

    private void OnUserLoggedIn(User user)
    {
        CurrentUser = user;
        RoleBannerText = user.FullName + " / " + user.Role;

        if (user.Role == UserRoles.Customer)
        {
            CurrentViewModel = new CustomerViewModel(user, _rentalService);
        }
        else if (user.Role == UserRoles.Staff)
        {
            CurrentViewModel = new StaffViewModel(user, _rentalService);
        }
        else
        {
            CurrentViewModel = new AdminViewModel(_rentalService);
        }
    }

    [RelayCommand]
    private void Logout()
    {
        CurrentUser = null;
        RoleBannerText = "Giris bekleniyor";
        CurrentViewModel = new AuthViewModel(_rentalService, OnUserLoggedIn);
    }
}