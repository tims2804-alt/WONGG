using System.Windows;

namespace Marketplace.WPF.Helpers;

public static class Ui
{
    public static void Error(Exception ex) => MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
    public static void Info(string text) => MessageBox.Show(text, "Marketplace", MessageBoxButton.OK, MessageBoxImage.Information);
    public static bool Confirm(string text) => MessageBox.Show(text, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
