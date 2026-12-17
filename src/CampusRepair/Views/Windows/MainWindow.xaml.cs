using System.Windows;
using CampusRepair.ViewModels;
using CampusRepair.Views.Pages;
using Wpf.Ui.Controls;

namespace CampusRepair.Views.Windows;

public partial class MainWindow : FluentWindow
{
    public MainWindow(MainWindowViewModel viewModel, IServiceProvider services)
    {
        InitializeComponent();
        DataContext = viewModel;
        RootNavigation.SetServiceProvider(services);
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        Navigate(typeof(DashboardPage));
    }

    // 供后续页面的导航交互使用；页面必须先注册到 DI。
    public bool Navigate(Type pageType) => RootNavigation.Navigate(pageType);
}
