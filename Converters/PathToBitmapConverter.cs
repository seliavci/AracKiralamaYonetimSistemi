using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Net.Http;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace AracKiralamaYonetimSistemi.Converters;

public class PathToBitmapConverter : IValueConverter
{
    public static readonly PathToBitmapConverter Instance = new();
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(5) };
    private static readonly ConcurrentDictionary<string, Bitmap?> Cache = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var path = (value as string)?.Trim();
        if (string.IsNullOrWhiteSpace(path))
            return null;

        try
        {
            var cacheKey = path;
            if (File.Exists(path))
                cacheKey = $"{path}|{File.GetLastWriteTimeUtc(path).Ticks}";

            return Cache.GetOrAdd(cacheKey, _ => LoadBitmap(path));
        }
        catch
        {
            return null;
        }
    }

    private static Bitmap? LoadBitmap(string path)
    {
        try
        {
            // 1. http / https URL ise
            if (Uri.TryCreate(path, UriKind.Absolute, out var remoteUri) &&
                (remoteUri.Scheme == Uri.UriSchemeHttp || remoteUri.Scheme == Uri.UriSchemeHttps))
            {
                using var stream = HttpClient.GetStreamAsync(remoteUri).GetAwaiter().GetResult();
                using var ms = new MemoryStream();
                stream.CopyTo(ms);
                ms.Position = 0;
                return new Bitmap(ms);
            }

            // 2. avares:// URI ise (Assets icindeki dosyalar icin)
            if (path.StartsWith("avares://", StringComparison.OrdinalIgnoreCase))
            {
                var uri = new Uri(path);
                if (AssetLoader.Exists(uri))
                    return new Bitmap(AssetLoader.Open(uri));
            }

            // 3. Dogrudan yerel dosya yolu ise
            if (File.Exists(path))
                return new Bitmap(path);

            // 4. Uygulama calisma klasorune gore goreceli yol ise
            var fullPath = Path.Combine(AppContext.BaseDirectory, path);
            if (File.Exists(fullPath))
                return new Bitmap(fullPath);

            // 5. Proje koku / Assets kisayolu icin avares:// denemesi
            var normalized = path.TrimStart('/', '\\').Replace('\\', '/');
            var fallbackUri = new Uri($"avares://AracKiralamaYonetimSistemi/{normalized}");
            if (AssetLoader.Exists(fallbackUri))
                return new Bitmap(AssetLoader.Open(fallbackUri));
        }
        catch
        {
            return null;
        }

        return null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
