using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Marketplace.WPF.Helpers;
using Marketplace.WPF.Models;
using Marketplace.WPF.Windows;

namespace Marketplace.WPF.Pages;

public partial class AdminPage : UserControl
{
    public AdminPage()
    {
        InitializeComponent();
        if (Session.CurrentUser?.Role != "Администратор")
        {
            IsEnabled = false;
            Ui.Info("Доступ запрещён. Эта страница доступна только администратору.");
        }
    }

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        if (Session.CurrentUser?.Role == "Администратор") await LoadAllAsync();
    }

    private async Task LoadAllAsync()
    {
        try
        {
            await LoadProductsAsync();
            CategoriesGrid.ItemsSource = await App.Api.GetAdminCategoriesAsync();
            PickupPointsGrid.ItemsSource = await App.Api.GetAdminPickupPointsAsync();
            StatusesComboBox.ItemsSource = await App.Api.GetStatusesAsync();
            if (StatusesComboBox.Items.Count > 0) StatusesComboBox.SelectedIndex = 0;
            await LoadOrdersAsync();
            await LoadReviewsAsync();
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async Task LoadProductsAsync() => ProductsGrid.ItemsSource = await App.Api.GetAdminProductsAsync();
    private async Task LoadOrdersAsync() => OrdersGrid.ItemsSource = await App.Api.GetAdminOrdersAsync();
    private async Task LoadReviewsAsync() => ReviewsGrid.ItemsSource = await App.Api.GetAdminReviewsAsync();

    private async void RefreshProducts_Click(object sender, RoutedEventArgs e)
    {
        try { await LoadProductsAsync(); } catch (Exception ex) { Ui.Error(ex); }
    }
    private async void RefreshOrders_Click(object sender, RoutedEventArgs e)
    {
        try { await LoadOrdersAsync(); } catch (Exception ex) { Ui.Error(ex); }
    }
    private async void RefreshReviews_Click(object sender, RoutedEventArgs e)
    {
        try { await LoadReviewsAsync(); } catch (Exception ex) { Ui.Error(ex); }
    }

    private async void AddProduct_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var categories = await App.Api.GetAdminCategoriesAsync();
            var editor = new ProductEditorWindow(categories) { Owner = Window.GetWindow(this) };
            if (editor.ShowDialog() != true || editor.Result == null) return;
            int id = await App.Api.CreateProductAsync(editor.Result);
            if (!string.IsNullOrWhiteSpace(editor.SelectedImagePath)) await App.Api.UploadProductImageAsync(id, editor.SelectedImagePath);
            await LoadProductsAsync();
            Ui.Info("Товар добавлен.");
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void EditProduct_Click(object sender, RoutedEventArgs e)
    {
        if (ProductsGrid.SelectedItem is not ProductDto product) { Ui.Info("Выберите товар."); return; }
        try
        {
            var categories = await App.Api.GetAdminCategoriesAsync();
            var editor = new ProductEditorWindow(categories, product) { Owner = Window.GetWindow(this) };
            if (editor.ShowDialog() != true || editor.Result == null) return;
            await App.Api.UpdateProductAsync(product.ProductId, editor.Result);
            if (!string.IsNullOrWhiteSpace(editor.SelectedImagePath)) await App.Api.UploadProductImageAsync(product.ProductId, editor.SelectedImagePath);
            await LoadProductsAsync();
            Ui.Info("Товар обновлён.");
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void DisableProduct_Click(object sender, RoutedEventArgs e)
    {
        if (ProductsGrid.SelectedItem is not ProductDto product) { Ui.Info("Выберите товар."); return; }
        if (!Ui.Confirm($"Снять товар «{product.ProductName}» с продажи?")) return;
        try { await App.Api.DisableProductAsync(product.ProductId); await LoadProductsAsync(); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void UploadImage_Click(object sender, RoutedEventArgs e)
    {
        if (ProductsGrid.SelectedItem is not ProductDto product) { Ui.Info("Выберите товар."); return; }
        var dialog = new OpenFileDialog { Filter = "Изображения|*.jpg;*.jpeg;*.png;*.webp", Title = "Выберите фотографию товара" };
        if (dialog.ShowDialog() != true) return;
        try { await App.Api.UploadProductImageAsync(product.ProductId, dialog.FileName); await LoadProductsAsync(); Ui.Info("Изображение загружено."); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private void CategoriesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoriesGrid.SelectedItem is CategoryDto item)
        {
            CategoryNameTextBox.Text = item.CategoryName;
            CategoryDescriptionTextBox.Text = item.Description ?? "";
        }
    }

    private void PickupPointsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PickupPointsGrid.SelectedItem is PickupPointDto item)
        {
            PointNameTextBox.Text = item.PointName;
            PointAddressTextBox.Text = item.Address;
            PointPhoneTextBox.Text = item.Phone ?? "";
            PointActiveCheckBox.IsChecked = item.IsActive;
        }
    }

    private async void AddCategory_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CategoryNameTextBox.Text)) { Ui.Info("Введите название категории."); return; }
        try
        {
            await App.Api.CreateCategoryAsync(new CategoryRequest(CategoryNameTextBox.Text.Trim(), CategoryDescriptionTextBox.Text.Trim()));
            CategoryNameTextBox.Clear(); CategoryDescriptionTextBox.Clear(); CategoriesGrid.ItemsSource = await App.Api.GetAdminCategoriesAsync();
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void UpdateCategory_Click(object sender, RoutedEventArgs e)
    {
        if (CategoriesGrid.SelectedItem is not CategoryDto category) { Ui.Info("Выберите категорию."); return; }
        try
        {
            await App.Api.UpdateCategoryAsync(category.CategoryId, new CategoryRequest(CategoryNameTextBox.Text.Trim(), CategoryDescriptionTextBox.Text.Trim()));
            CategoriesGrid.ItemsSource = await App.Api.GetAdminCategoriesAsync();
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void DeleteCategory_Click(object sender, RoutedEventArgs e)
    {
        if (CategoriesGrid.SelectedItem is not CategoryDto category) { Ui.Info("Выберите категорию."); return; }
        if (!Ui.Confirm("Удалить выбранную категорию? У категории не должно быть товаров.")) return;
        try { await App.Api.DeleteCategoryAsync(category.CategoryId); CategoriesGrid.ItemsSource = await App.Api.GetAdminCategoriesAsync(); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private PickupPointRequest CurrentPointRequest() => new(PointNameTextBox.Text.Trim(), PointAddressTextBox.Text.Trim(), PointPhoneTextBox.Text.Trim(), PointActiveCheckBox.IsChecked == true);

    private async void AddPoint_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(PointNameTextBox.Text) || string.IsNullOrWhiteSpace(PointAddressTextBox.Text)) { Ui.Info("Укажите название и адрес ПВЗ."); return; }
        try { await App.Api.CreatePickupPointAsync(CurrentPointRequest()); PickupPointsGrid.ItemsSource = await App.Api.GetAdminPickupPointsAsync(); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void UpdatePoint_Click(object sender, RoutedEventArgs e)
    {
        if (PickupPointsGrid.SelectedItem is not PickupPointDto point) { Ui.Info("Выберите ПВЗ."); return; }
        if (string.IsNullOrWhiteSpace(PointNameTextBox.Text) || string.IsNullOrWhiteSpace(PointAddressTextBox.Text)) { Ui.Info("Укажите название и адрес ПВЗ."); return; }
        try { await App.Api.UpdatePickupPointAsync(point.PickupPointId, CurrentPointRequest()); PickupPointsGrid.ItemsSource = await App.Api.GetAdminPickupPointsAsync(); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void DeletePoint_Click(object sender, RoutedEventArgs e)
    {
        if (PickupPointsGrid.SelectedItem is not PickupPointDto point) { Ui.Info("Выберите ПВЗ."); return; }
        if (!Ui.Confirm("Отключить выбранный ПВЗ?")) return;
        try { await App.Api.DeletePickupPointAsync(point.PickupPointId); PickupPointsGrid.ItemsSource = await App.Api.GetAdminPickupPointsAsync(); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void ChangeStatus_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not AdminOrderDto order) { Ui.Info("Выберите заказ."); return; }
        if (StatusesComboBox.SelectedItem is not OrderStatusDto status) { Ui.Info("Выберите статус."); return; }
        try { await App.Api.UpdateOrderStatusAsync(order.OrderId, status.OrderStatusId); await LoadOrdersAsync(); }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void DeleteReview_Click(object sender, RoutedEventArgs e)
    {
        if (ReviewsGrid.SelectedItem is not AdminReviewDto review) { Ui.Info("Выберите отзыв."); return; }
        if (!Ui.Confirm("Удалить выбранный отзыв?")) return;
        try { await App.Api.DeleteReviewAsync(review.ReviewId); await LoadReviewsAsync(); }
        catch (Exception ex) { Ui.Error(ex); }
    }
}
