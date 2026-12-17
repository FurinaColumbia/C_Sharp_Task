using System.Windows.Controls;
using CampusRepair.ViewModels;

namespace CampusRepair.Views.Pages;

public partial class DashboardPage : Page
{
    public DashboardPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
