using CommunityToolkit.Mvvm.ComponentModel;

namespace CampusRepair.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    public string ApplicationTitle { get; } = "校园报修管理系统";
}
