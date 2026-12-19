using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using AracKiralamaYonetimSistemi.Converters;
using AracKiralamaYonetimSistemi.ViewModels;

namespace AracKiralamaYonetimSistemi.Views;

public partial class CustomerView : UserControl
{
    public CustomerView()
    {
        InitializeComponent();
    }

    private void OpenImagePreview()
    {
        if (DataContext is not CustomerViewModel vm ||
            vm.SelectedVehicle == null ||
            string.IsNullOrWhiteSpace(vm.SelectedVehicle.ImagePath))
        {
            return;
        }

        var bitmap = PathToBitmapConverter.Instance.Convert(
            vm.SelectedVehicle.ImagePath,
            typeof(Bitmap),
            null,
            CultureInfo.CurrentCulture) as Bitmap;

        if (bitmap != null)
        {
            PreviewImage.Source = bitmap;
            ImagePreviewOverlay.IsVisible = true;
        }
    }

    private void OnVehicleImageClick(object? sender, PointerPressedEventArgs e)
    {
        OpenImagePreview();
    }

    private void OnInspectImageClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        OpenImagePreview();
    }

    private void OnCloseImagePreview(object? sender, PointerPressedEventArgs e)
    {
        ImagePreviewOverlay.IsVisible = false;
    }

    private void OnCloseButtonClick(object? sender, RoutedEventArgs e)
    {
        ImagePreviewOverlay.IsVisible = false;
    }
}