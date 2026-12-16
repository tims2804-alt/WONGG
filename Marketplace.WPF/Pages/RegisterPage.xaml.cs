using System.Windows;
using System.Windows.Controls;
using Marketplace.WPF.Helpers;
using Marketplace.WPF.Models;

namespace Marketplace.WPF.Pages;

public partial class RegisterPage : UserControl
{
    public RegisterPage()
    {
        InitializeComponent();
    }

    private async void Register_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(LoginTextBox.Text) || string.IsNullOrEmpty(PasswordInput.Password) || string.IsNullOrEmpty(ConfirmPasswordInput.Password))
            {
                Ui.Info("Заполните все поля.");
                return;
            }

            if (PasswordInput.Password != ConfirmPasswordInput.Password)
            {
                Ui.Info("Пароли не совпадают.");
                return;
            }

            AuthResponse response = await App.Api.RegisterAsync(LoginTextBox.Text.Trim(), PasswordInput.Password, ConfirmPasswordInput.Password);
            Session.Set(response);
            var main = (MainWindow)Window.GetWindow(this)!;
            main.RefreshMenu();
            main.NavigateCatalog();
        }
        catch (Exception ex) { Ui.Error(ex); }
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        ((MainWindow)Window.GetWindow(this)!).ShowPage(new LoginPage());
    }
}
