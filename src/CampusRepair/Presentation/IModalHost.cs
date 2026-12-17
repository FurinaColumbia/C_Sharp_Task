using System.Windows;

namespace CampusRepair.Presentation;

/// <summary>
/// 模态浮层宿主。承载带复杂内容的视图（详情、编辑），显示与关闭由主窗口统一管理。
/// </summary>
public interface IModalHost
{
    /// <summary>
    /// 显示模态内容并等待其关闭。返回内容是否产生了有效操作（保存、状态更新等）。
    /// </summary>
    Task<bool> ShowAsync(string title, UIElement content, IDialogViewModel viewModel);
}
