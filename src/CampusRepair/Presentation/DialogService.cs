using CampusRepair.ViewModels;
using CampusRepair.Views.Dialogs;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace CampusRepair.Presentation;

/// <summary>
/// 对话框服务。简单确认与提示使用 WPF UI ContentDialog；
/// 带复杂内容的详情与编辑使用模态浮层，由主窗口托管。
/// </summary>
public sealed class DialogService(
    IContentDialogService dialogs,
    IModalHost modalHost,
    IServiceProvider services) : IDialogService
{
    public async Task<bool> ConfirmAsync(string title, string message, string confirmText = "确定",
        string cancelText = "取消", bool destructive = false)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            PrimaryButtonText = confirmText,
            CloseButtonText = cancelText,
            DefaultButton = ContentDialogButton.Close,
            PrimaryButtonAppearance = destructive ? ControlAppearance.Danger : ControlAppearance.Primary
        };

        ContentDialogResult result = await dialogs.ShowAsync(dialog, CancellationToken.None);
        return result == ContentDialogResult.Primary;
    }

    public async Task AlertAsync(string title, string message, string closeText = "关闭")
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            CloseButtonText = closeText,
            DefaultButton = ContentDialogButton.Close
        };
        await dialogs.ShowAsync(dialog, CancellationToken.None);
    }

    public async Task<bool> ShowRepairDetailAsync(int orderId)
    {
        var viewModel = services.GetService(typeof(RepairDetailViewModel)) as RepairDetailViewModel
            ?? throw new InvalidOperationException("未注册报修详情 ViewModel。");
        var view = new RepairDetailDialog { DataContext = viewModel };
        await viewModel.LoadAsync(orderId);
        return await modalHost.ShowAsync("报修详情", view, viewModel);
    }

    public async Task<bool> ShowRepairEditAsync(int orderId)
    {
        var viewModel = services.GetService(typeof(RepairEditViewModel)) as RepairEditViewModel
            ?? throw new InvalidOperationException("未注册报修编辑 ViewModel。");
        var view = new RepairEditDialog { DataContext = viewModel };
        await viewModel.LoadAsync(orderId);
        return await modalHost.ShowAsync("编辑报修单", view, viewModel);
    }
}
