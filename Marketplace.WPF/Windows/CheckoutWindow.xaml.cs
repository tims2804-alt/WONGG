using System.Windows;
using System.Windows.Controls;
using Marketplace.WPF.Models;

namespace Marketplace.WPF.Windows;

public partial class CheckoutWindow : Window
{
    private readonly decimal _total;
    private readonly int? _productId;
    private readonly int _quantity;
    private bool _ready;
    private bool _sending;

    public CheckoutWindow(decimal total, int? productId = null, int quantity = 1)
    {
        InitializeComponent();
        _total = total;
        _productId = productId;
        _quantity = quantity;
        TotalText.Text = $"К оплате: {total:0.##} ₽";
        Loaded += async (_, _) => await LoadOptionsAsync();
        Closing += (_, e) => e.Cancel = _sending;
    }

    private async Task LoadOptionsAsync()
    {
        try
        {
            var methods = await App.Api.GetDeliveryMethodsAsync();
            var allowed = methods.Where(m => m.DeliveryMethodId == 2 ||
                (m.DeliveryMethodId == 1 && _total > 600m)).ToList();
            var points = await App.Api.GetPickupPointsAsync();
            PickupComboBox.ItemsSource = points;
            if (points.Count > 0) PickupComboBox.SelectedIndex = 0;
            MethodComboBox.ItemsSource = allowed;
            MethodHint.Text = _total <= 600m ? "Доставка по адресу доступна при сумме заказа больше 600 ₽."
                : allowed.Any(m => m.DeliveryMethodId == 1) ? "Выберите доставку по адресу или самовывоз."
                : "Способ «Доставка» отсутствует в справочнике сервера.";
            _ready = true;
            if (allowed.Count > 0) MethodComboBox.SelectedIndex = 0;
            UpdateFields();
        }
        catch (Exception ex) { ErrorText.Text = ex.Message; }
    }

    private void MethodComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateFields();

    private void UpdateFields()
    {
        if (!_ready) return;
        bool delivery = MethodComboBox.SelectedValue is 1;
        bool pickup = MethodComboBox.SelectedValue is 2;
        AddressPanel.Visibility = delivery ? Visibility.Visible : Visibility.Collapsed;
        PickupPanel.Visibility = pickup ? Visibility.Visible : Visibility.Collapsed;
        ErrorText.Text = pickup && PickupComboBox.Items.Count == 0 ? "Нет доступных пунктов выдачи."
            : !delivery && !pickup ? "Нет доступных способов получения." : "";
        Submit.IsEnabled = ErrorText.Text.Length == 0;
    }

    private CheckoutRequest? GetRequest()
    {
        if (MethodComboBox.SelectedValue is 2 && PickupComboBox.SelectedValue is int point)
            return new CheckoutRequest(2, null, point);
        if (MethodComboBox.SelectedValue is not 1 || _total <= 600m) return null;
        foreach (var (field, message) in new[] {
            (City, "Укажите город или населённый пункт."),
            (Street, "Укажите улицу или микрорайон."), (House, "Укажите дом.") })
        {
            if (!string.IsNullOrWhiteSpace(field.Text)) continue;
            ErrorText.Text = message;
            field.Focus();
            return null;
        }
        string address = $"{City.Text.Trim()}, {Street.Text.Trim()}, д. {House.Text.Trim()}";
        if (!string.IsNullOrWhiteSpace(Apartment.Text)) address += $", кв./офис {Apartment.Text.Trim()}";
        return new CheckoutRequest(1, address, null);
    }

    private async void Submit_Click(object sender, RoutedEventArgs e)
    {
        if (_sending || GetRequest() is not { } request) return;
        _sending = true;
        IsEnabled = false;
        try
        {
            if (_productId is int id)
                await App.Api.BuyNowAsync(new BuyNowRequest(id, _quantity, request.DeliveryMethodId,
                    request.DeliveryAddress, request.PickupPointId));
            else await App.Api.CheckoutCartAsync(request);
            _sending = false;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            _sending = false;
            IsEnabled = true;
            ErrorText.Text = ex.Message;
        }
    }
}
