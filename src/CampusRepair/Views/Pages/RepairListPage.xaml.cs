using System.Windows.Controls;
using CampusRepair.ViewModels;

namespace CampusRepair.Views.Pages;

public partial class RepairListPage : Page
{
    private readonly RepairListViewModel _viewModel;

    public RepairListPage(RepairListViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        _viewModel = viewModel;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e) =>
        await _viewModel.AttachAsync();

    private void OnUnloaded(object sender, System.Windows.RoutedEventArgs e) => _viewModel.Detach();
}
