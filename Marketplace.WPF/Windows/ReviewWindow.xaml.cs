using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Marketplace.WPF.Models;
using Marketplace.WPF.Helpers;

namespace Marketplace.WPF.Windows;

public partial class ReviewWindow : Window
{
    private readonly int _id;
    private int _rating;
    private bool _sending;

    private ReviewWindow(int id, string name)
    {
        InitializeComponent();
        _id = id;
        ProductTitle.Text = name;
        Stars.ItemsSource = Enumerable.Range(1, 5);
        Closing += (_, e) => e.Cancel = _sending;
    }

    public static async Task<bool> OpenAsync(Window owner, int id, string name)
    {
        var user = Session.CurrentUser;
        if (user == null || id <= 0) return false;
        var reviews = await App.Api.GetReviewsAsync(id);
        if (Session.CurrentUser != user || !owner.IsVisible) return false;
        var mine = reviews.FirstOrDefault(r => r.UserLogin == user.Login);
        if (mine != null)
        {
            Ui.Info($"Вы уже оценили товар «{name}» на {mine.Rating} из 5.\n{mine.ReviewText}");
            return false;
        }
        return new ReviewWindow(id, name) { Owner = owner }.ShowDialog() == true;
    }

    private void Rate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: int rating }) return;
        _rating = rating;
        RatingText.Text = $"{rating} из 5";
        Publish.IsEnabled = true;
        for (int i = 0; i < Stars.Items.Count; i++)
        {
            if (Stars.ItemContainerGenerator.ContainerFromIndex(i) is ContentPresenter presenter &&
                VisualTreeHelper.GetChildrenCount(presenter) > 0 &&
                VisualTreeHelper.GetChild(presenter, 0) is Button star)
                star.Foreground = i < rating ? Brushes.DarkGoldenrod : Brushes.DarkGray;
        }
    }

    private async void Publish_Click(object sender, RoutedEventArgs e)
    {
        if (_sending || _rating is < 1 or > 5) return;
        _sending = true;
        IsEnabled = false;
        try
        {
            await App.Api.AddReviewAsync(_id, _rating, ReviewText.Text.Trim());
            _sending = false;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            _sending = false;
            IsEnabled = true;
            Error.Text = ex.Message;
        }
    }
}
