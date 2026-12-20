using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace AracKiralamaYonetimSistemi.Converters;

public class BoolToFeedbackBrushConverter : IValueConverter
{
    public static readonly BoolToFeedbackBrushConverter Instance = new();
    private static readonly IBrush ErrorBrush = new SolidColorBrush(Color.Parse("#F87171"));
    private static readonly IBrush SuccessBrush = new SolidColorBrush(Color.Parse("#4ADE80"));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is true ? ErrorBrush : SuccessBrush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
