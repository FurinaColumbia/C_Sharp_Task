using System.Windows.Controls;
using CampusRepair.ViewModels;

namespace CampusRepair.Views.Pages;

public partial class RepairCreatePage : Page
{
    public RepairCreatePage(RepairCreateViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
