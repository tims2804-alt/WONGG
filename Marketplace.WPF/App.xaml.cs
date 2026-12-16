using System.Windows;
using Marketplace.WPF.Services;

namespace Marketplace.WPF;

public partial class App : Application
{
    public static ApiService Api { get; } = new("https://localhost:7043/");
}
