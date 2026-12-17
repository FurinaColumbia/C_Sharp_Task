using CommunityToolkit.Mvvm.ComponentModel;

namespace CampusRepair.ViewModels;

// 功能占位：由任务认领者实现页面数据与命令。
public partial class RepairCreateViewModel : ObservableObject
{
    public string Title { get; } = "报修登记";
}
