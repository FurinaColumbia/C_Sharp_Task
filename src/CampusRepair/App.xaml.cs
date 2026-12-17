using System.Windows;
using CampusRepair.Data;
using CampusRepair.Presentation;
using CampusRepair.Services;
using CampusRepair.ViewModels;
using CampusRepair.Views.Pages;
using CampusRepair.Views.Windows;
using Microsoft.Extensions.DependencyInjection;
using Wpf.Ui;

namespace CampusRepair;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        services.AddSingleton<MainWindow>();
        services.AddSingleton<MainWindowViewModel>();

        services.AddTransient<DashboardPage>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<RepairCreatePage>();
        services.AddTransient<RepairCreateViewModel>();
        services.AddTransient<RepairListPage>();
        services.AddTransient<RepairListViewModel>();
        services.AddTransient<SettingsPage>();
        services.AddTransient<SettingsViewModel>();

        // 对话框使用的 ViewModel；表单由编辑对话框与登记页面共用。
        services.AddTransient<RepairFormViewModel>();
        services.AddTransient<RepairDetailViewModel>();
        services.AddTransient<RepairEditViewModel>();

        // 前端基础设施（不含业务规则）
        services.AddSingleton<ISnackbarService, SnackbarService>();
        services.AddSingleton<IContentDialogService, ContentDialogService>();
        services.AddSingleton<IPageNavigator, PageNavigator>();
        services.AddSingleton<IRepairDataNotifier, RepairDataNotifier>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IFileDialogService, FileDialogService>();
        services.AddSingleton<IAppThemeService, AppThemeService>();
        // 模态浮层由主窗口承载，解析同一实例。
        services.AddSingleton<IModalHost>(provider => provider.GetRequiredService<MainWindow>());

        services.AddCampusRepairBackend();
        _services = services.BuildServiceProvider();
        try
        {
            _services.GetRequiredService<DatabaseInitializer>().Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"无法初始化本地数据库：{ex.Message}", "启动失败", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        var theme = _services.GetRequiredService<IAppThemeService>();
        MainWindow = _services.GetRequiredService<MainWindow>();
        try
        {
            // 先应用持久化主题再显示窗口，避免主题闪烁。
            theme.InitializeAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"无法读取主题设置：{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
