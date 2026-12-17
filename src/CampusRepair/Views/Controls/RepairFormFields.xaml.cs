using System.Windows.Controls;

namespace CampusRepair.Views.Controls;

/// <summary>报修表单字段，登记页面与编辑对话框共用。DataContext 为 RepairFormViewModel。</summary>
public partial class RepairFormFields : UserControl
{
    public RepairFormFields() => InitializeComponent();
}
