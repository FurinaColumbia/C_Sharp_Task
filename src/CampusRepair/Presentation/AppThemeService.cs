using System.Windows;
using System.Windows.Media;
using CampusRepair.Models.Enums;
using CampusRepair.Services.Contracts;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace CampusRepair.Presentation;

/// <summary>
/// 主题的实际应用由前端完成：把持久化设置映射为 WPF UI 主题并即时生效。
/// 设置值仍由 ISettingsService 负责保存。
/// </summary>
public interface IAppThemeService
{
    AppTheme CurrentSetting { get; }

    /// <summary>读取持久化主题并应用；读取失败时保持当前主题。</summary>
    Task InitializeAsync();

    /// <summary>应用并持久化主题。</summary>
    Task SetThemeAsync(AppTheme theme);

    /// <summary>关联窗口并开始跟随系统主题变化。</summary>
    void Attach(Window window);
}

public sealed class AppThemeService : IAppThemeService
{
    private readonly ISettingsService _settings;
    private bool _applying;

    public AppThemeService(ISettingsService settings) => _settings = settings;

    public AppTheme CurrentSetting { get; private set; } = AppTheme.System;

    public void Attach(Window window)
    {
        // 监听系统主题消息，使“跟随系统”在运行期间同样有效。
        SystemThemeWatcher.Watch(window, WindowBackdropType.Auto, false);
        ApplicationThemeManager.Changed += OnApplicationThemeChanged;
    }

    public async Task InitializeAsync()
    {
        try
        {
            CurrentSetting = await _settings.GetThemeAsync();
        }
        catch (Exception)
        {
            // 数据库或设置记录异常时不应阻止启动，退回系统主题。
            CurrentSetting = AppTheme.System;
        }

        Apply(CurrentSetting);
    }

    public async Task SetThemeAsync(AppTheme theme)
    {
        if (!Enum.IsDefined(theme))
            throw new ArgumentException("主题类型无效。", nameof(theme));

        CurrentSetting = theme;
        Apply(theme);
        await _settings.SetThemeAsync(theme);
    }

    private void OnApplicationThemeChanged(ApplicationTheme currentApplicationTheme, Color systemAccent) => Reapply();

    /// <summary>系统主题变化后，按当前设置重新解析，避免系统监听覆盖显式选择。</summary>
    private void Reapply()
    {
        if (_applying)
            return;

        ApplicationTheme target = Resolve(CurrentSetting);
        if (ApplicationThemeManager.GetAppTheme() == target)
            return;

        Apply(CurrentSetting);
    }

    private void Apply(AppTheme setting)
    {
        ApplicationTheme target = Resolve(setting);
        _applying = true;
        try
        {
            ApplicationThemeManager.Apply(target, WindowBackdropType.Auto, false);
        }
        finally
        {
            _applying = false;
        }
    }

    private static ApplicationTheme Resolve(AppTheme setting) => setting switch
    {
        AppTheme.Light => ApplicationTheme.Light,
        AppTheme.Dark => ApplicationTheme.Dark,
        _ => ResolveSystem()
    };

    private static ApplicationTheme ResolveSystem()
    {
        SystemTheme system = ApplicationThemeManager.GetSystemTheme();
        return system switch
        {
            SystemTheme.Dark => ApplicationTheme.Dark,
            SystemTheme.HC1 or SystemTheme.HC2 or SystemTheme.HCBlack or SystemTheme.HCWhite =>
                ApplicationTheme.HighContrast,
            SystemTheme.Light or SystemTheme.Sunrise or SystemTheme.Flow or SystemTheme.Glow
                or SystemTheme.CapturedMotion => ApplicationTheme.Light,
            _ => ApplicationTheme.Light
        };
    }
}
