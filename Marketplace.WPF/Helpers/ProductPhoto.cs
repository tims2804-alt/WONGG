using Marketplace.WPF.Models;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Marketplace.WPF.Helpers;

internal static class ProductPhoto
{
    private static readonly Lazy<BitmapImage> Sheet = new(() =>
        new BitmapImage(new Uri("pack://application:,,,/Assets/Catalog.png")));

    public static Task<BitmapSource?> GetAsync(ProductDto product) =>
        GetAsync(product.ProductName, product.ImagePath);

    public static async Task<BitmapSource?> GetAsync(string name, string? path)
    {
        if (!string.IsNullOrWhiteSpace(path))
            return await App.Api.LoadImageAsync(path);

        int index = name switch
        {
            "Блокнот А5" => 0, "Пенал" => 1, "Беспроводная мышь" => 2,
            "Наушники" => 3, "Кружка" => 4, "Настольная лампа" => 5, _ => -1
        };
        if (index < 0) return null;
        var sheet = Sheet.Value;
        int w = sheet.PixelWidth / 3, h = sheet.PixelHeight / 2;
        return new CroppedBitmap(sheet, new Int32Rect(index % 3 * w + 2, index / 3 * h + 2, w - 4, h - 4));
    }
}

