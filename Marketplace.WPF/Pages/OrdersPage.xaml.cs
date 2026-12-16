using System.Windows;
using System.Windows.Controls;
using Marketplace.WPF.Helpers;
using Marketplace.WPF.Models;

namespace Marketplace.WPF.Pages;

public partial class OrdersPage : UserControl
{
    private string _sort = "new";

    public OrdersPage() => InitializeComponent();

    private async void Page_Loaded(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            OrdersGrid.ItemsSource = await App.Api.GetOrdersAsync(_sort);
            EmptyText.Visibility = OrdersGrid.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private async void Newest_Click(object sender, RoutedEventArgs e) { _sort = "new"; await LoadAsync(); }
    private async void Oldest_Click(object sender, RoutedEventArgs e) { _sort = "old"; await LoadAsync(); }
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async void Review_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: OrderLineDto item } button) return;
        button.IsEnabled = false;
        try
        {
            if (await Marketplace.WPF.Windows.ReviewWindow.OpenAsync(Window.GetWindow(this)!,
                item.ProductId, item.ProductNameSnapshot))
            {
                foreach (var line in OrdersGrid.Items.Cast<OrderDto>().SelectMany(o => o.Items)
                             .Where(line => line.ProductId == item.ProductId))
                    line.HasReview = true;

                Ui.Info("Отзыв опубликован.");
            }
        }
        catch (Exception ex) { Ui.Error(ex); }
        finally { button.ClearValue(IsEnabledProperty); }
    }
    private async void Cancel_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: OrderDto order }) return;
        if (!Ui.Confirm($"Отменить заказ №{order.OrderId}?")) return;
        try { await App.Api.CancelOrderAsync(order.OrderId); await LoadAsync(); }
        catch (Exception ex) { Ui.Error(ex); }
    }
}




