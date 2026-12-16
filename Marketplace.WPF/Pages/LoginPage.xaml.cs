using System.Windows;
using System.Windows.Controls;
using Marketplace.WPF.Helpers;
using Marketplace.WPF.Models;

namespace Marketplace.WPF.Pages;

public partial class LoginPage : UserControl
{
    public LoginPage()
    {
        InitializeComponent();
    }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(LoginTextBox.Text) || string.IsNullOrEmpty(PasswordInput.Password))
            {
                Ui.Info("Введите логин и пароль.");
                return;
            }

            AuthResponse response = await App.Api.LoginAsync(LoginTextBox.Text.Trim(), PasswordInput.Password);
            Session.Set(response);
            var main = (MainWindow)Window.GetWindow(this)!;
            main.RefreshMenu();
            main.NavigateCatalog();
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private void Register_Click(object sender, RoutedEventArgs e)
    {
        ((MainWindow)Window.GetWindow(this)!).ShowPage(new RegisterPage());
    }
}
