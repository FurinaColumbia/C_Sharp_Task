using System.Windows.Controls;

namespace CampusRepair.Views.Dialogs;

/// <summary>报修详情对话框内容：基本信息、流转历史与状态更新。DataContext 为 RepairDetailViewModel。</summary>
public partial class RepairDetailDialog : UserControl
{
    public RepairDetailDialog() => InitializeComponent();
}
