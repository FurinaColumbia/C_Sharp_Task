using System.Collections.ObjectModel;
using CampusRepair.Models;
using CampusRepair.Models.Enums;
using CampusRepair.Presentation;
using CampusRepair.Services.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CampusRepair.ViewModels;

/// <summary>报修详情对话框：展示字段、状态流转历史，并支持按顺序更新状态。</summary>
public sealed partial class RepairDetailViewModel : ObservableObject, IDialogViewModel
{
    private readonly IRepairOrderService _orders;
    private readonly IRepairDataNotifier _notifier;

    public RepairDetailViewModel(IRepairOrderService orders, IRepairDataNotifier notifier)
    {
        _orders = orders;
        _notifier = notifier;
    }

    public event EventHandler<bool>? CloseRequested;

    public ObservableCollection<RepairStatusHistory> History { get; } = new();

    [ObservableProperty]
    private RepairOrder? _order;

    [ObservableProperty]
    private string _remark = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool CanAdvance => Order is not null && NextStatus is not null && !IsBusy;

    /// <summary>下一允许的状态：待处理 → 处理中 → 已完成。</summary>
    public RepairStatus? NextStatus => Order?.Status switch
    {
        RepairStatus.Pending => RepairStatus.InProgress,
        RepairStatus.InProgress => RepairStatus.Completed,
        _ => null
    };

    public string AdvanceButtonText => NextStatus switch
    {
        RepairStatus.InProgress => "开始处理",
        RepairStatus.Completed => "标记完成",
        _ => "无可用操作"
    };

    public string NextStatusHint => NextStatus switch
    {
        RepairStatus.InProgress => "下一步：待处理 → 处理中",
        RepairStatus.Completed => "下一步：处理中 → 已完成",
        _ => "该报修单已完成，状态不可再变更。"
    };

    public async Task LoadAsync(int orderId)
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            RepairOrder? loaded = await _orders.GetByIdAsync(orderId);
            if (loaded is null)
            {
                ErrorMessage = "该报修单不存在或已被删除。";
                Order = null;
                History.Clear();
                return;
            }

            Order = loaded;
            await ReloadHistoryAsync(orderId);
        }
        catch (Exception ex)
        {
            ErrorMessage = ErrorText.Describe(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task AdvanceStatusAsync()
    {
        if (Order is null || NextStatus is not RepairStatus target || IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            Order = await _orders.ChangeStatusAsync(Order.Id, target, Remark);
            Remark = string.Empty;
            await ReloadHistoryAsync(Order.Id);
            _notifier.NotifyDataChanged();
        }
        catch (Exception ex)
        {
            ErrorMessage = ErrorText.Describe(ex);
            // 记录可能已被他人修改，重新读取以保持界面与数据一致。
            await LoadAsync(Order.Id);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, false);

    private async Task ReloadHistoryAsync(int orderId)
    {
        IReadOnlyList<RepairStatusHistory> history = await _orders.GetHistoryAsync(orderId);
        History.Clear();
        foreach (RepairStatusHistory entry in history)
            History.Add(entry);
    }

    partial void OnOrderChanged(RepairOrder? value)
    {
        OnPropertyChanged(nameof(NextStatus));
        OnPropertyChanged(nameof(AdvanceButtonText));
        OnPropertyChanged(nameof(NextStatusHint));
        OnPropertyChanged(nameof(CanAdvance));
    }

    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(CanAdvance));

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));
}
