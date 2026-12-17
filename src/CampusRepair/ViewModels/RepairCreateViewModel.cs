using CampusRepair.Models;
using CampusRepair.Presentation;
using CampusRepair.Services.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CampusRepair.ViewModels;

/// <summary>报修登记页面：校验、提交反馈与表单清空。</summary>
public sealed partial class RepairCreateViewModel : ViewModelBase
{
    private readonly IRepairOrderService _orders;
    private readonly INotificationService _notification;
    private readonly IRepairDataNotifier _notifier;

    public RepairCreateViewModel(
        IRepairOrderService orders,
        INotificationService notification,
        IRepairDataNotifier notifier)
        : base(notifier)
    {
        _orders = orders;
        _notification = notification;
        _notifier = notifier;
        Form = new RepairFormViewModel(orders);
    }

    public string Title { get; } = "报修登记";

    public string Subtitle { get; } = "填写报修信息，提交后生成报修单";

    public RepairFormViewModel Form { get; }

    [ObservableProperty]
    private bool _isSubmitting;

    public override async Task RefreshAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            await Form.LoadCategoriesAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ErrorText.Describe(ex);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task SubmitAsync()
    {
        if (IsSubmitting)
            return;

        if (!Form.Validate())
        {
            _notification.Error("请检查表单中标出的内容。", "信息未填写完整");
            return;
        }

        IsSubmitting = true;
        try
        {
            RepairOrder created = await _orders.CreateAsync(Form.BuildInput());
            _notification.Success($"报修单 {created.Number} 已登记。", "提交成功");
            Form.Reset();
            _notifier.NotifyDataChanged();
        }
        catch (Exception ex)
        {
            _notification.Error(ErrorText.Describe(ex));
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    [RelayCommand]
    private void Clear()
    {
        Form.Reset();
        _notification.Info("表单已清空。");
    }
}
