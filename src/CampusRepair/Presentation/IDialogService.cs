namespace CampusRepair.Presentation;

/// <summary>自定义内容对话框的 ViewModel 通过该事件请求关闭宿主对话框。</summary>
public interface IDialogViewModel
{
    /// <summary>true 表示内容已产生有效操作（保存、状态更新等）。</summary>
    event EventHandler<bool>? CloseRequested;
}

public interface IDialogService
{
    /// <summary>确认对话框，返回用户是否确认。destructive 为 true 时主按钮显示为危险色。</summary>
    Task<bool> ConfirmAsync(string title, string message, string confirmText = "确定",
        string cancelText = "取消", bool destructive = false);

    /// <summary>仅提示的对话框。</summary>
    Task AlertAsync(string title, string message, string closeText = "关闭");

    /// <summary>查看报修详情、状态流转历史并可更新状态。返回是否发生过状态更新。</summary>
    Task<bool> ShowRepairDetailAsync(int orderId);

    /// <summary>编辑报修单。返回是否已保存。</summary>
    Task<bool> ShowRepairEditAsync(int orderId);
}
