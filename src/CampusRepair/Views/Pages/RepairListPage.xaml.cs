using System.Windows.Controls;
using CampusRepair.ViewModels;

namespace CampusRepair.Views.Pages;

public partial class RepairListPage : Page
{
    public RepairListPage(RepairListViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
