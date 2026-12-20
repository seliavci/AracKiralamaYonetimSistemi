using System;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralamaYonetimSistemi.ViewModels;

public partial class AuthViewModel : ViewModelBase
{
    private readonly RentalService _rentalService;
    private readonly Action<User> _onLoginSuccess;

    public AuthViewModel(RentalService rentalService, Action<User> onLoginSuccess)
    {
        _rentalService = rentalService;
        _onLoginSuccess = onLoginSuccess;
    }

    [ObservableProperty]
    private bool _isRegisterMode;

    // Giriş alanları
    [ObservableProperty]
    private string _loginEmail = "musteri@demo.com";

    [ObservableProperty]
    private string _loginPassword = "Musteri123";

    // Kayıt alanları
    [ObservableProperty]
    private string _registerFullName = string.Empty;

    [ObservableProperty]
    private string _registerEmail = string.Empty;

    [ObservableProperty]
    private string _registerPassword = string.Empty;

    [ObservableProperty]
    private string _registerPhone = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isErrorMessage;

    partial void OnIsRegisterModeChanged(bool value)
    {
        StatusMessage = string.Empty;
        IsErrorMessage = false;
    }

    [RelayCommand]
    private void SwitchToLogin() => IsRegisterMode = false;

    [RelayCommand]
    private void SwitchToRegister() => IsRegisterMode = true;

    [RelayCommand]
    private void FillDemoCredentials(string role)
    {
        IsRegisterMode = false;
        StatusMessage = string.Empty;
        IsErrorMessage = false;

        switch (role)
        {
            case "Admin":
                LoginEmail = "admin@demo.com";
                LoginPassword = "Admin123";
                break;
            case "Staff":
                LoginEmail = "personel@demo.com";
                LoginPassword = "Personel123";
                break;
            case "Customer":
            default:
                LoginEmail = "musteri@demo.com";
                LoginPassword = "Musteri123";
                break;
        }
    }

    [RelayCommand]
    private void Login()
    {
        try
        {
            var email = (LoginEmail ?? string.Empty).Trim();
            var password = LoginPassword ?? string.Empty;

            var result = _rentalService.Login(email, password);
            if (!result.Success || result.User == null)
            {
                IsErrorMessage = true;
                StatusMessage = result.Message;
                return;
            }

            LoginEmail = email;
            IsErrorMessage = false;
            StatusMessage = result.Message;
            _onLoginSuccess(result.User);
        }
        catch (Exception ex)
        {
            IsErrorMessage = true;
            StatusMessage = $"Giriş sırasında hata oluştu: {ex.Message}";
            Console.WriteLine(ex);
        }
    }

    [RelayCommand]
    private void Register()
    {
        try
        {
            var result = _rentalService.RegisterCustomer(
                RegisterFullName,
                RegisterEmail,
                RegisterPassword,
                RegisterPhone);

            if (!result.Success || result.User == null)
            {
                IsErrorMessage = true;
                StatusMessage = result.Message;
                return;
            }

            RegisterFullName = string.Empty;
            RegisterEmail = string.Empty;
            RegisterPassword = string.Empty;
            RegisterPhone = string.Empty;

            IsErrorMessage = false;
            StatusMessage = result.Message;
            _onLoginSuccess(result.User);
        }
        catch (Exception ex)
        {
            IsErrorMessage = true;
            StatusMessage = $"Kayıt sırasında hata oluştu: {ex.Message}";
            Console.WriteLine(ex);
        }
    }
}