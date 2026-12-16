using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Marketplace.WPF.Helpers;
using Marketplace.WPF.Models;
using Marketplace.WPF.Windows;

namespace Marketplace.WPF.Pages;

public partial class CartPage : UserControl
{
    private sealed class Row(CartLineDto item) : INotifyPropertyChanged
    {
        public CartLineDto Item { get; } = item;
        public int Quantity { get; private set; } = item.Quantity;
        public bool Available => Item.IsAvailable && Item.StockQuantity > 0;
        public bool CanIncrease => Quantity < Item.StockQuantity;
        public bool CanReduce => Quantity > 1;
        public decimal Sum => Quantity * Item.UnitPrice;
        public string Stock => Available ? $"В наличии · {Item.StockQuantity} шт." : "Недоступен";
        public Task Saving { get; set; } = Task.CompletedTask;
        public event PropertyChangedEventHandler? PropertyChanged;
        public void Set(int value)
        {
            Quantity = value;
            foreach (var key in new[] { nameof(Quantity), nameof(Sum), nameof(CanReduce), nameof(CanIncrease) })
                PropertyChanged?.Invoke(this, new(key));
        }
    }

    private List<Row> _rows = [];
    public CartPage() => InitializeComponent();
    private async void Page_Loaded(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            var cart = await App.Api.GetCartAsync();
            _rows = cart.Items.Select(item => new Row(item)).ToList();
            CartGrid.ItemsSource = _rows;
            Hint.Text = "";
            UpdateTotal();
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private void UpdateTotal()
    {
        CountText.Text = $"Всего: {_rows.Sum(r => (long)r.Quantity)} шт.";
        TotalText.Text = $"Итого: {_rows.Sum(r => r.Sum):0.##} ₽";
        EmptyText.Visibility = _rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Checkout.IsEnabled = _rows.Count > 0 && _rows.All(r => r.Available && r.Quantity <= r.Item.StockQuantity);
    }

    private async void Photo_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Border { DataContext: Row row } border) return;
        var photo = await ProductPhoto.GetAsync(row.Item.ProductName, row.Item.ImagePath);
        if (border.DataContext == row && photo != null)
            border.Background = new ImageBrush(photo) { Stretch = Stretch.UniformToFill };
    }

    private void Step_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Row row, Tag: string step })
            Change(row, step == "1" ? row.Quantity + 1 : Math.Min(row.Item.StockQuantity, row.Quantity - 1));
    }

    private void Quantity_LostFocus(object sender, KeyboardFocusChangedEventArgs e) => Commit((TextBox)sender);

    private void Quantity_KeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox box) return;
        if (e.Key == Key.Enter) Commit(box);
        else if (e.Key == Key.Escape) box.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
        else return;
        e.Handled = true;
        box.SelectAll();
    }

    private void Commit(TextBox box)
    {
        if (box.DataContext is not Row row) return;
        if (!int.TryParse(box.Text, out int value) || value < 1 || value > row.Item.StockQuantity)
            Hint.Text = $"Введите целое число от 1 до {row.Item.StockQuantity}.";
        else if (value != row.Quantity) Change(row, value);
        box.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
    }

    private void Change(Row row, int quantity)
    {
        if (!row.Available || quantity < 1 || quantity > row.Item.StockQuantity) return;
        Hint.Text = "";
        row.Set(quantity);
        UpdateTotal();
        if (row.Saving.IsCompleted) row.Saving = SaveAsync(row);
    }

    // One writer per line. Rapid clicks update the target while the previous request is in flight.
    private async Task SaveAsync(Row row)
    {
        try
        {
            while (row.Quantity != row.Item.Quantity)
            {
                int target = row.Quantity;
                await App.Api.UpdateCartItemAsync(row.Item.CartItemId, target);
                row.Item.Quantity = target;
            }
        }
        catch (Exception ex)
        {
            row.Set(row.Item.Quantity);
            UpdateTotal();
            Hint.Text = "Не удалось изменить количество. " + ex.Message;
        }
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Row row } || !Ui.Confirm($"Удалить «{row.Item.ProductName}» из корзины?")) return;
        IsEnabled = false;
        try
        {
            await Task.WhenAll(_rows.Select(r => r.Saving));
            await App.Api.RemoveCartItemAsync(row.Item.CartItemId);
            await LoadAsync();
        }
        catch (Exception ex) { Ui.Error(ex); }
        finally { IsEnabled = true; }
    }

    private async void Checkout_Click(object sender, RoutedEventArgs e)
    {
        IsEnabled = false;
        try
        {
            await Task.WhenAll(_rows.Select(r => r.Saving));
            if (Hint.Text.Length > 0) { Ui.Info(Hint.Text); Hint.Text = ""; return; }
            var cart = await App.Api.GetCartAsync();
            if (cart.Items.Count == 0) { await LoadAsync(); return; }
            var window = new CheckoutWindow(cart.TotalAmount) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
            {
                await LoadAsync();
                Ui.Info("Заказ оформлен. Посмотреть его можно в разделе «Мои заказы».");
            }
        }
        catch (Exception ex) { Ui.Error(ex); }
        finally { IsEnabled = true; }
    }
}
