using CampusRepair.Models.Enums;
using CampusRepair.Presentation;
using CampusRepair.Services.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CampusRepair.ViewModels;

/// <summary>设置页面：主题切换、数据库路径查看、演示数据生成。</summary>
public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settings;
    private readonly IAppThemeService _theme;
    private readonly IDemoDataService _demoData;
    private readonly IDialogService _dialog;
    private readonly INotificationService _notification;
    private readonly IRepairDataNotifier _notifier;

    public SettingsViewModel(
        ISettingsService settings,
        IAppThemeService theme,
        IDemoDataService demoData,
        IDialogService dialog,
        INotificationService notification,
        IRepairDataNotifier notifier)
        : base(notifier)
    {
        _settings = settings;
        _theme = theme;
        _demoData = demoData;
        _dialog = dialog;
        _notification = notification;
        _notifier = notifier;
    }

    public string Title { get; } = "设置";

    public string Subtitle { get; } = "外观、数据与演示数据";

    public IReadOnlyList<EnumOption<AppTheme>> ThemeOptions => FormOptions.Themes;

    public string DatabaseFilePath => _settings.DatabaseFilePath;

    [ObservableProperty]
    private EnumOption<AppTheme> _selectedTheme = FormOptions.Themes[2];

    [ObservableProperty]
    private bool _isGenerating;

    public override async Task RefreshAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            AppTheme stored = await _settings.GetThemeAsync();
            SelectedTheme = FormOptions.Themes.FirstOrDefault(x => x.Value == stored)
                ?? FormOptions.Themes[2];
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
    private async Task SelectThemeAsync(EnumOption<AppTheme>? option)
    {
        if (option is null || option.Value == SelectedTheme.Value)
            return;

        AppTheme previous = SelectedTheme.Value;
        try
        {
            await _theme.SetThemeAsync(option.Value);
            SelectedTheme = option;
            _notification.Success($"已切换为{option.Text}主题。");
        }
        catch (Exception ex)
        {
            SelectedTheme = FormOptions.Themes.FirstOrDefault(x => x.Value == previous)
                ?? FormOptions.Themes[2];
            _notification.Error(ErrorText.Describe(ex), "主题切换失败");
        }
    }

    [RelayCommand]
    private async Task GenerateDemoDataAsync()
    {
        if (IsGenerating)
            return;

        try
        {
            bool confirmed = await _dialog.ConfirmAsync(
                "生成演示数据",
                "将补充 12 条虚构演示报修记录（编号以 DEMO- 开头）。\n已有数据不会被删除或覆盖，重复生成不会产生重复记录。",
                "生成",
                "取消");
            if (!confirmed)
                return;

            IsGenerating = true;
            int added = await _demoData.GenerateAsync();
            _notification.Success(added > 0
                ? $"已新增 {added} 条演示报修记录。"
                : "演示数据已存在，未新增记录。", "生成完成");
            _notifier.NotifyDataChanged();
        }
        catch (Exception ex)
        {
            _notification.Error(ErrorText.Describe(ex), "生成失败");
        }
        finally
        {
            IsGenerating = false;
        }
    }

    [RelayCommand]
    private void CopyDatabasePath()
    {
        try
        {
            System.Windows.Clipboard.SetText(DatabaseFilePath);
            _notification.Success("数据库路径已复制到剪贴板。");
        }
        catch (Exception ex)
        {
            _notification.Error(ErrorText.Describe(ex), "复制失败");
        }
    }
}
