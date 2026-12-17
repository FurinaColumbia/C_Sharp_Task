using System.Windows.Controls;
using CampusRepair.ViewModels;

namespace CampusRepair.Views.Pages;

public partial class DashboardPage : Page
{
    private readonly DashboardViewModel _viewModel;

    public DashboardPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        _viewModel = viewModel;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    // 进入页面时重新查询，并仅在页面可见期间订阅数据变更。
    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e) =>
        await _viewModel.AttachAsync();

    private void OnUnloaded(object sender, System.Windows.RoutedEventArgs e) => _viewModel.Detach();
}
