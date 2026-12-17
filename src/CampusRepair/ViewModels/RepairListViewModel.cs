using System.Collections.ObjectModel;
using System.IO;
using CampusRepair.Models;
using CampusRepair.Models.Enums;
using CampusRepair.Presentation;
using CampusRepair.Services.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CampusRepair.ViewModels;

/// <summary>报修管理页面：列表、关键词搜索、组合筛选、排序、详情/编辑/删除、状态更新与 CSV 导出。</summary>
public sealed partial class RepairListViewModel : ViewModelBase
{
    private readonly IRepairOrderService _orders;
    private readonly ICsvExportService _csv;
    private readonly IDialogService _dialog;
    private readonly IFileDialogService _fileDialog;
    private readonly INotificationService _notification;
    private readonly IRepairDataNotifier _notifier;

    public RepairListViewModel(
        IRepairOrderService orders,
        ICsvExportService csv,
        IDialogService dialog,
        IFileDialogService fileDialog,
        INotificationService notification,
        IRepairDataNotifier notifier)
        : base(notifier)
    {
        _orders = orders;
        _csv = csv;
        _dialog = dialog;
        _fileDialog = fileDialog;
        _notification = notification;
        _notifier = notifier;
    }

    public string Title { get; } = "报修管理";

    public string Subtitle { get; } = "搜索、筛选并处理报修单";

    public ObservableCollection<RepairOrder> Orders { get; } = new();

    public ObservableCollection<CategoryFilterOption> CategoryFilters { get; } = new();

    public IReadOnlyList<EnumOption<RepairStatus?>> StatusFilters => FormOptions.StatusFilters;

    public IReadOnlyList<EnumOption<RepairSort>> SortOptions => FormOptions.Sorts;

    [ObservableProperty]
    private string _keyword = string.Empty;

    [ObservableProperty]
    private CategoryFilterOption _selectedCategoryFilter = FormOptions.CategoryFilters[0];

    [ObservableProperty]
    private EnumOption<RepairStatus?> _selectedStatusFilter = FormOptions.StatusFilters[0];

    [ObservableProperty]
    private EnumOption<RepairSort> _selectedSort = FormOptions.Sorts[0];

    [ObservableProperty]
    private RepairOrder? _selectedOrder;

    [ObservableProperty]
    private int _resultCount;

    [ObservableProperty]
    private bool _hasOrders;

    public bool HasNoOrders => !HasOrders;

    public bool HasSelection => SelectedOrder is not null;

    public override async Task RefreshAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            if (CategoryFilters.Count == 0)
            {
                IReadOnlyList<RepairCategory> categories = await _orders.GetCategoriesAsync();
                foreach (CategoryFilterOption option in FormOptions.CategoryFilters)
                    CategoryFilters.Add(option);
                foreach (RepairCategory category in categories)
                    CategoryFilters.Add(new CategoryFilterOption(category.Id, category.Name));
            }

            IReadOnlyList<RepairOrder> results = await _orders.SearchAsync(BuildQuery());
            Orders.Clear();
            foreach (RepairOrder order in results)
                Orders.Add(order);

            ResultCount = results.Count;
            HasOrders = results.Count > 0;
            SelectedOrder = null;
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

    /// <summary>当前筛选条件，同时用于列表查询和 CSV 导出。</summary>
    public RepairQuery BuildQuery() => new(
        Keyword: string.IsNullOrWhiteSpace(Keyword) ? null : Keyword.Trim(),
        CategoryId: SelectedCategoryFilter?.Id,
        Status: SelectedStatusFilter?.Value,
        Sort: SelectedSort?.Value ?? RepairSort.CreatedNewest);

    [RelayCommand]
    private async Task SearchAsync() => await RefreshAsync();

    [RelayCommand]
    private async Task ResetFiltersAsync()
    {
        Keyword = string.Empty;
        SelectedCategoryFilter = CategoryFilters.FirstOrDefault() ?? FormOptions.CategoryFilters[0];
        SelectedStatusFilter = FormOptions.StatusFilters[0];
        SelectedSort = FormOptions.Sorts[0];
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task ViewDetailAsync(RepairOrder? order)
    {
        RepairOrder? target = order ?? SelectedOrder;
        if (target is null)
            return;

        try
        {
            await _dialog.ShowRepairDetailAsync(target.Id);
        }
        catch (Exception ex)
        {
            _notification.Error(ErrorText.Describe(ex));
        }
    }

    [RelayCommand]
    private async Task EditAsync(RepairOrder? order)
    {
        RepairOrder? target = order ?? SelectedOrder;
        if (target is null)
            return;

        try
        {
            if (await _dialog.ShowRepairEditAsync(target.Id))
                _notifier.NotifyDataChanged();
        }
        catch (Exception ex)
        {
            _notification.Error(ErrorText.Describe(ex));
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(RepairOrder? order)
    {
        RepairOrder? target = order ?? SelectedOrder;
        if (target is null)
            return;

        try
        {
            bool confirmed = await _dialog.ConfirmAsync(
                "删除报修单",
                $"确定永久删除报修单 {target.Number}（{target.ReporterName}）吗？\n删除后该单据及其状态流转历史无法恢复。",
                "删除",
                "取消",
                destructive: true);
            if (!confirmed)
                return;

            await _orders.DeleteAsync(target.Id);
            _notification.Success($"报修单 {target.Number} 已删除。");
            _notifier.NotifyDataChanged();
        }
        catch (Exception ex)
        {
            _notification.Error(ErrorText.Describe(ex));
            await RefreshAsync();
        }
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        try
        {
            string suggested = $"报修单_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            string? path = _fileDialog.AskSavePath(suggested, "CSV 文件 (*.csv)|*.csv|所有文件 (*.*)|*.*");
            if (path is null)
                return;

            int exported;
            await using (FileStream output = File.Create(path))
                exported = await _csv.ExportAsync(BuildQuery(), output);

            _notification.Success($"已导出 {exported} 条记录到 {Path.GetFileName(path)}。", "导出完成");
        }
        catch (Exception ex)
        {
            _notification.Error(ErrorText.Describe(ex), "导出失败");
        }
    }

    partial void OnHasOrdersChanged(bool value) => OnPropertyChanged(nameof(HasNoOrders));

    partial void OnSelectedOrderChanged(RepairOrder? value) => OnPropertyChanged(nameof(HasSelection));
}
