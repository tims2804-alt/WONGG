using Marketplace.WPF.Services;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

using Marketplace.WPF.Helpers;
using Marketplace.WPF.Models;
using Marketplace.WPF.Windows;

namespace Marketplace.WPF.Pages;

public partial class CatalogPage : UserControl
{
    public bool FavoritesOnly { get; set; }
    private int _searchVersion;
    public CatalogPage()
    {
        InitializeComponent();
    }

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            if (FavoritesOnly) PageTitle.Text = "Избранное";
            var categories = await App.Api.GetCategoriesAsync();
            CategoryComboBox.ItemsSource = new[] { new CategoryDto { CategoryId = 0, CategoryName = "Все категории" } }.Concat(categories).ToList();
            CategoryComboBox.DisplayMemberPath = "CategoryName";
            CategoryComboBox.SelectedValuePath = "CategoryId";
            CategoryComboBox.SelectedIndex = 0;
            await SearchAsync();
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async Task SearchAsync()
    {
        decimal? min = ParsePrice(MinPriceTextBox.Text);
        decimal? max = ParsePrice(MaxPriceTextBox.Text);
        int? categoryId = CategoryComboBox.SelectedValue is int id && id > 0 ? id : null;
        int version = ++_searchVersion;
        string search = SearchTextBox.Text.Trim();
        bool available = AvailableOnlyCheckBox.IsChecked == true;
        List<ProductDto> products;
        if (FavoritesOnly)
        {
            var saved = await FavoriteActions.ReadAsync();
            products = saved.Where(p => p.ProductName.Contains(search, StringComparison.OrdinalIgnoreCase)
                && (!categoryId.HasValue || p.CategoryId == categoryId)
                && (!min.HasValue || p.Price >= min)
                && (!max.HasValue || p.Price <= max)
                && (!available || p.CanBuy)).ToList();
            EmptyText.Text = saved.Count == 0 ? "Здесь пока пусто. Нажмите на сердечко в каталоге."
                : "Среди избранных товаров ничего не найдено. Сбросьте фильтры.";
        }
        else
        {
            products = await App.Api.GetProductsAsync(search, categoryId, min, max, available);
            var ids = (await FavoriteActions.ReadAsync()).Select(p => p.ProductId).ToHashSet();
            foreach (var product in products) product.IsFavorite = ids.Contains(product.ProductId);
        }
        if (version != _searchVersion) return;
        ProductsGrid.ItemsSource = products;
        CountText.Text = $"Найдено: {products.Count}";
        EmptyText.Visibility = products.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Scroller.ScrollToTop();
    }

    private static decimal? ParsePrice(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal result) ||
            decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out result)) return result;
        throw new InvalidOperationException("Некорректно указана цена фильтра.");
    }

    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        SearchTextBox.Clear();
        MinPriceTextBox.Clear();
        MaxPriceTextBox.Clear();
        CategoryComboBox.SelectedIndex = 0;
        AvailableOnlyCheckBox.IsChecked = false;
        try { await SearchAsync(); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void Photo_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is Image image && image.DataContext is ProductDto product)
        {
            var photo = await ProductPhoto.GetAsync(product);
            if (ReferenceEquals(image.DataContext, product)) image.Source = photo;
        }
    }

    private async void Search_Click(object sender, RoutedEventArgs e)
    {
        try { await SearchAsync(); }
        catch (Exception ex) { Ui.Error(ex); }
    }



    private void Details_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ProductDto product }) { Ui.Info("Выберите товар."); return; }
        ((MainWindow)Window.GetWindow(this)!).ShowPage(new ProductDetailsPage(product.ProductId));
    }

    private async void AddCart_Click(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin() || sender is not Button { DataContext: ProductDto product }) return;
        if (FavoritesOnly)
        {
            await UpdateFavoriteAsync(product, true);
            return;
        }
        try { await App.Api.AddCartItemAsync(product.ProductId, 1); Ui.Info("Товар добавлен в корзину."); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void ToggleFavorite_Click(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin() || sender is not Button { DataContext: ProductDto product }) return;
        await UpdateFavoriteAsync(product, false);
    }

    private async Task UpdateFavoriteAsync(ProductDto product, bool move)
    {
        var card = ProductsGrid.ItemContainerGenerator.ContainerFromItem(product) as FrameworkElement;
        if (card == null || !card.IsEnabled) return;
        card.IsEnabled = false;
        try
        {
            await FavoriteActions.ChangeAsync(product, move);
            if (FavoritesOnly) await SearchAsync();
            if (move) Ui.Info("Товар перенесён в корзину.");
        }
        catch (Exception ex) { Ui.Error(ex); }
        finally { card.IsEnabled = true; }
    }
    private void BuyNow_Click(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin()) return;
        if (sender is not Button { DataContext: ProductDto product }) { Ui.Info("Выберите товар."); return; }
        var window = new CheckoutWindow(product.Price, product.ProductId, 1) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true) Ui.Info("Заказ оформлен.");
    }

    private bool RequireLogin()
    {
        if (Session.CurrentUser != null) return true;
        Ui.Info("Для этого действия необходимо войти в аккаунт.");
        ((MainWindow)Window.GetWindow(this)!).ShowPage(new LoginPage());
        return false;
    }
}


