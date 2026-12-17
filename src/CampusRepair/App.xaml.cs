using System.Windows;
using CampusRepair.ViewModels;
using CampusRepair.Views.Pages;
using CampusRepair.Views.Windows;
using Microsoft.Extensions.DependencyInjection;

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

        // 数据库和业务服务由对应任务负责人在此注册。
        _services = services.BuildServiceProvider();
        MainWindow = _services.GetRequiredService<MainWindow>();
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
