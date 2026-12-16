using System.Windows;
using System.Windows.Controls;
using Marketplace.WPF.Models;
using Marketplace.WPF.Pages;

namespace Marketplace.WPF;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        RefreshMenu();
        NavigateCatalog();
    }

    public void ShowPage(UserControl page) => PageHost.Content = page;

    public void RefreshMenu()
    {
        bool signedIn = Session.CurrentUser != null;
        FavoritesButton.Visibility = signedIn ? Visibility.Visible : Visibility.Collapsed;
        CartButton.Visibility = signedIn ? Visibility.Visible : Visibility.Collapsed;
        OrdersButton.Visibility = signedIn ? Visibility.Visible : Visibility.Collapsed;
        AdminButton.Visibility = Session.CurrentUser?.Role == "Администратор" ? Visibility.Visible : Visibility.Collapsed;
        LoginButton.Visibility = signedIn ? Visibility.Collapsed : Visibility.Visible;
        RegisterButton.Visibility = signedIn ? Visibility.Collapsed : Visibility.Visible;
        LogoutButton.Visibility = signedIn ? Visibility.Visible : Visibility.Collapsed;
        UserText.Text = signedIn ? $"{Session.CurrentUser!.Login} ({Session.CurrentUser.Role})" : "Гость";
    }

    public void NavigateCatalog() => ShowPage(new CatalogPage());

    private void Catalog_Click(object sender, RoutedEventArgs e) => NavigateCatalog();
    private void Favorites_Click(object sender, RoutedEventArgs e) => ShowPage(new FavoritesPage());
    private void Cart_Click(object sender, RoutedEventArgs e) => ShowPage(new CartPage());
    private void Orders_Click(object sender, RoutedEventArgs e) => ShowPage(new OrdersPage());
    private void Admin_Click(object sender, RoutedEventArgs e) => ShowPage(new AdminPage());
    private void Login_Click(object sender, RoutedEventArgs e) => ShowPage(new LoginPage());
    private void Register_Click(object sender, RoutedEventArgs e) => ShowPage(new RegisterPage());

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        Session.Clear();
        RefreshMenu();
        NavigateCatalog();
    }
}
