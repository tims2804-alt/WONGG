using Marketplace.WPF.Services;
using System.Windows;
using System.Windows.Controls;
using Marketplace.WPF.Helpers;
using Marketplace.WPF.Models;
using Marketplace.WPF.Windows;

namespace Marketplace.WPF.Pages;

public partial class ProductDetailsPage : UserControl
{
    private readonly int _productId;
    private ProductDto? _product;

    public ProductDetailsPage(int productId)
    {
        InitializeComponent();
        _productId = productId;

    }

    private async void Page_Loaded(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            FavoriteButton.IsEnabled = false;
            _product = await App.Api.GetProductAsync(_productId);
            ProductInfoText.Text = $"{_product.ProductName}\n\nЦена: {_product.Price:0.##} ₽\nКатегория: {_product.CategoryName}\n" +
                $"{_product.StockLabel}\nВ упаковке: {_product.PackageQuantity?.ToString() ?? "не указано"}\n" +
                $"Оценка: {_product.AverageRating} ({_product.ReviewCount} отзывов)\n\n{_product.Description}";
            ProductImage.Source = await ProductPhoto.GetAsync(_product);
            CartAction.IsEnabled = BuyAction.IsEnabled = _product.CanBuy;
            var reviews = await App.Api.GetReviewsAsync(_productId);
            ReviewsGrid.ItemsSource = reviews;
            _product.IsFavorite = (await FavoriteActions.ReadAsync()).Any(p => p.ProductId == _productId);
            FavoriteButton.DataContext = _product;
            FavoriteButton.IsEnabled = true;
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void AddCart_Click(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin()) return;
        try { await App.Api.AddCartItemAsync(_productId, 1); Ui.Info("Товар добавлен в корзину."); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void ToggleFavorite_Click(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin()) return;
        if (_product == null) return;
        FavoriteButton.IsEnabled = false;
        try { await FavoriteActions.ChangeAsync(_product); }
        catch (Exception ex) { Ui.Error(ex); }
        finally { FavoriteButton.IsEnabled = true; }
    }

    private void BuyNow_Click(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin() || _product == null) return;
        var window = new CheckoutWindow(_product.Price, _product.ProductId, 1) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true) Ui.Info("Заказ оформлен.");
    }

    private bool RequireLogin()
    {
        if (Session.CurrentUser != null) return true;
        Ui.Info("Сначала войдите в аккаунт.");
        ((MainWindow)Window.GetWindow(this)!).ShowPage(new LoginPage());
        return false;
    }
}




