using System.Windows;
using CampusRepair.Presentation;
using CampusRepair.ViewModels;
using CampusRepair.Views.Pages;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace CampusRepair.Views.Windows;

public partial class MainWindow : FluentWindow, IModalHost
{
    private readonly IServiceProvider _services;
    private readonly IAppThemeService _theme;

    public MainWindow(
        MainWindowViewModel viewModel,
        IServiceProvider services,
        ISnackbarService snackbar,
        IContentDialogService dialogs,
        IPageNavigator navigator,
        IAppThemeService theme)
    {
        InitializeComponent();
        DataContext = viewModel;
        _services = services;
        _theme = theme;

        RootNavigation.SetServiceProvider(services);
        snackbar.SetSnackbarPresenter(RootSnackbar);
        dialogs.SetDialogHost(RootDialogHost);
        navigator.Attach(RootNavigation);
        _theme.Attach(this);

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        Navigate(typeof(DashboardPage));
    }

    // 供页面的导航交互使用；页面必须先注册到 DI。
    public bool Navigate(Type pageType) => RootNavigation.Navigate(pageType);

    /// <summary>显示模态浮层，并等待内容通过命令请求关闭。</summary>
    public Task<bool> ShowAsync(string title, UIElement content, IDialogViewModel viewModel)
    {
        var completion = new TaskCompletionSource<bool>();

        void Close(bool result)
        {
            viewModel.CloseRequested -= OnViewModelClose;
            RootModal.CloseRequested -= OnOverlayClose;
            RootModal.SetContent(string.Empty, null);
            RootModal.Visibility = Visibility.Collapsed;
            completion.TrySetResult(result);
        }

        void OnViewModelClose(object? sender, bool value) => Close(value);

        void OnOverlayClose(object? sender, EventArgs e) => Close(false);

        viewModel.CloseRequested += OnViewModelClose;
        RootModal.CloseRequested += OnOverlayClose;
        RootModal.SetContent(title, content);
        RootModal.Visibility = Visibility.Visible;

        return completion.Task;
    }
}
