using System.Windows;
using CampusRepair.Data;
using CampusRepair.Services;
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
        MainWindow = _services.GetRequiredService<MainWindow>();
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
