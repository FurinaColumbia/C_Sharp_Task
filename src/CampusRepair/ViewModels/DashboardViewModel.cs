using System.Collections.ObjectModel;
using CampusRepair.Models;
using CampusRepair.Models.Enums;
using CampusRepair.Presentation;
using CampusRepair.Services.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CampusRepair.Views.Pages;

namespace CampusRepair.ViewModels;

/// <summary>首页仪表盘：状态数量、状态分布与分类分布图表、最近待处理报修。</summary>
public sealed partial class DashboardViewModel : ViewModelBase
{
    private const int RecentCount = 6;

    private readonly IStatisticsService _statistics;
    private readonly IRepairOrderService _orders;

    public DashboardViewModel(
        IStatisticsService statistics,
        IRepairOrderService orders,
        IRepairDataNotifier notifier,
        IPageNavigator navigator)
        : base(notifier)
    {
        _statistics = statistics;
        _orders = orders;
        OpenRepairListCommand = new RelayCommand(() => navigator.Navigate(typeof(RepairListPage)));
    }

    public string Title { get; } = "首页";

    public string Subtitle { get; } = "报修概览与待办";

    public ObservableCollection<StatusSegment> StatusSegments { get; } = new();

    public ObservableCollection<CategoryBarItem> CategoryBars { get; } = new();

    public ObservableCollection<RepairOrder> RecentPending { get; } = new();

    public IRelayCommand OpenRepairListCommand { get; }

    [ObservableProperty]
    private int _total;

    [ObservableProperty]
    private int _pending;

    [ObservableProperty]
    private int _inProgress;

    [ObservableProperty]
    private int _completed;

    [ObservableProperty]
    private bool _hasOrders;

    /// <summary>状态分布分段条的比例，供 XAML 星号列宽绑定。</summary>
    [ObservableProperty]
    private double _pendingRatio;

    [ObservableProperty]
    private double _inProgressRatio;

    [ObservableProperty]
    private double _completedRatio;

    public bool HasNoOrders => !HasOrders;

    [ObservableProperty]
    private bool _hasRecentPending;

    public bool HasNoRecentPending => !HasRecentPending;

    public override async Task RefreshAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            RepairStatistics statistics = await _statistics.GetStatisticsAsync();
            IReadOnlyList<RepairOrder> pendingOrders = await _orders.SearchAsync(
                new RepairQuery(Status: RepairStatus.Pending, Sort: RepairSort.PriorityHighest));

            Total = statistics.Total;
            Pending = statistics.Pending;
            InProgress = statistics.InProgress;
            Completed = statistics.Completed;
            HasOrders = statistics.Total > 0;

            StatusSegments.Clear();
            foreach (StatusSegment segment in ChartMath.BuildStatusSegments(
                         statistics.Pending, statistics.InProgress, statistics.Completed))
                StatusSegments.Add(segment);

            PendingRatio = ChartMath.Ratio(statistics.Pending, statistics.Total);
            InProgressRatio = ChartMath.Ratio(statistics.InProgress, statistics.Total);
            CompletedRatio = ChartMath.Ratio(statistics.Completed, statistics.Total);

            int max = statistics.Categories.Count == 0 ? 0 : statistics.Categories.Max(x => x.Count);
            CategoryBars.Clear();
            foreach (CategoryCount category in statistics.Categories
                         .OrderByDescending(x => x.Count).ThenBy(x => x.CategoryId))
                CategoryBars.Add(new CategoryBarItem(category.CategoryName, category.Count,
                    ChartMath.Normalized(category.Count, max), "SystemAccentColorPrimaryBrush"));

            RecentPending.Clear();
            foreach (RepairOrder order in pendingOrders.Take(RecentCount))
                RecentPending.Add(order);
            HasRecentPending = RecentPending.Count > 0;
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

    partial void OnHasOrdersChanged(bool value) => OnPropertyChanged(nameof(HasNoOrders));

    partial void OnHasRecentPendingChanged(bool value) => OnPropertyChanged(nameof(HasNoRecentPending));
}
