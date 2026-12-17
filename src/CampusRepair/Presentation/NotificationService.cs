using Wpf.Ui;
using Wpf.Ui.Controls;

namespace CampusRepair.Presentation;

/// <summary>界面操作反馈（Snackbar）。</summary>
public interface INotificationService
{
    void Success(string message, string? title = null);

    void Error(string message, string? title = null);

    void Info(string message, string? title = null);
}

public sealed class NotificationService(ISnackbarService snackbar) : INotificationService
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    public void Success(string message, string? title = null) =>
        Show(title ?? "操作成功", message, ControlAppearance.Success, SymbolRegular.Checkmark24);

    public void Error(string message, string? title = null) =>
        Show(title ?? "操作失败", message, ControlAppearance.Danger, SymbolRegular.ErrorCircle24);

    public void Info(string message, string? title = null) =>
        Show(title ?? "提示", message, ControlAppearance.Info, SymbolRegular.Info24);

    private void Show(string title, string message, ControlAppearance appearance, SymbolRegular symbol) =>
        snackbar.Show(title, message, appearance, new SymbolIcon { Symbol = symbol }, Timeout);
}
