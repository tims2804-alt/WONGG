using System.Globalization;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using Marketplace.WPF.Helpers;
using Marketplace.WPF.Models;

namespace Marketplace.WPF.Windows;

public partial class ProductEditorWindow : Window
{
    public ProductRequest? Result { get; private set; }
    public string? SelectedImagePath { get; private set; }
    private readonly string? _existingImagePath;

    public ProductEditorWindow(List<CategoryDto> categories, ProductDto? product = null)
    {
        InitializeComponent();
        _existingImagePath = product?.ImagePath;
        CategoryComboBox.ItemsSource = categories;

        WindowTitleText.Text = product == null ? "Добавление товара" : "Редактирование товара";
        Title = WindowTitleText.Text;

        if (product != null)
        {
            NameTextBox.Text = product.ProductName;
            PriceTextBox.Text = product.Price.ToString(CultureInfo.InvariantCulture);
            DescriptionTextBox.Text = product.Description ?? "";
            CategoryComboBox.SelectedValue = product.CategoryId;
            StockTextBox.Text = product.StockQuantity.ToString();
            PackageTextBox.Text = product.PackageQuantity?.ToString() ?? "";
            AvailableCheckBox.IsChecked = product.IsAvailable;
            ImageNameText.Text = string.IsNullOrWhiteSpace(product.ImagePath) ? "Изображение не выбрано" : Path.GetFileName(product.ImagePath);
        }
        else if (categories.Count > 0)
        {
            CategoryComboBox.SelectedIndex = 0;
        }
    }

    private void SelectImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Изображения|*.jpg;*.jpeg;*.png;*.webp",
            Title = "Выберите фотографию товара"
        };
        if (dialog.ShowDialog(this) == true)
        {
            SelectedImagePath = dialog.FileName;
            ImageNameText.Text = Path.GetFileName(SelectedImagePath);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameTextBox.Text)) { Ui.Info("Введите название товара."); return; }
        if (string.IsNullOrWhiteSpace(DescriptionTextBox.Text)) { Ui.Info("Заполните описание товара."); return; }
        if (!decimal.TryParse(PriceTextBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal price) &&
            !decimal.TryParse(PriceTextBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out price))
        { Ui.Info("Укажите корректную цену."); return; }
        if (!int.TryParse(StockTextBox.Text, out int stock) || stock < 0)
        { Ui.Info("Количество на складе должно быть неотрицательным целым числом."); return; }

        int? package = null;
        if (!string.IsNullOrWhiteSpace(PackageTextBox.Text))
        {
            if (!int.TryParse(PackageTextBox.Text, out int value) || value <= 0) { Ui.Info("Количество в упаковке должно быть положительным числом."); return; }
            package = value;
        }
        if (CategoryComboBox.SelectedValue is not int categoryId) { Ui.Info("Выберите категорию."); return; }
        if (price < 0) { Ui.Info("Цена не может быть отрицательной."); return; }

        Result = new ProductRequest(NameTextBox.Text.Trim(), price, DescriptionTextBox.Text.Trim(), categoryId,
            _existingImagePath, stock, package, AvailableCheckBox.IsChecked == true);
        DialogResult = true;
    }
}

