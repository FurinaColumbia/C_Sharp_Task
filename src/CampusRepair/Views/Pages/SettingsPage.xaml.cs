using System.Windows.Controls;
using CampusRepair.ViewModels;

namespace CampusRepair.Views.Pages;

public partial class SettingsPage : Page
{
    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
