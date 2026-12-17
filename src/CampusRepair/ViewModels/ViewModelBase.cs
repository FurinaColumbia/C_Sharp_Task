using CommunityToolkit.Mvvm.ComponentModel;
using CampusRepair.Presentation;

namespace CampusRepair.ViewModels;

/// <summary>
/// 页面 ViewModel 基类。页面进入时调用 <see cref="AttachAsync"/>，
/// 离开时调用 <see cref="Detach"/>；数据变更通知只在页面可见期间订阅，避免重复刷新和泄漏。
/// </summary>
public abstract partial class ViewModelBase : ObservableObject
{
    private readonly IRepairDataNotifier _notifier;
    private bool _attached;

    protected ViewModelBase(IRepairDataNotifier notifier) => _notifier = notifier;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    /// <summary>重新查询页面数据。实现方负责捕获异常并写入 <see cref="ErrorMessage"/>。</summary>
    public abstract Task RefreshAsync();

    public async Task AttachAsync()
    {
        if (!_attached)
        {
            _attached = true;
            _notifier.DataChanged += OnDataChanged;
        }

        await RefreshAsync();
    }

    public void Detach()
    {
        if (!_attached)
            return;

        _attached = false;
        _notifier.DataChanged -= OnDataChanged;
    }

    private async void OnDataChanged(object? sender, EventArgs e)
    {
        try
        {
            await RefreshAsync();
        }
        catch (Exception)
        {
            // RefreshAsync 自身负责异常反馈；此处仅防止 async void 抛出到消息循环。
        }
    }

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));
}
