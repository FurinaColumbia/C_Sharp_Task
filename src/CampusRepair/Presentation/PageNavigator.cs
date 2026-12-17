using Wpf.Ui.Controls;

namespace CampusRepair.Presentation;

/// <summary>
/// 页面导航。页面由 NavigationView 通过 DI 创建，这里只负责发起导航，
/// 避免 ViewModel 直接依赖具体控件。
/// </summary>
public interface IPageNavigator
{
    /// <summary>由主窗口在加载时关联导航控件。</summary>
    void Attach(NavigationView navigation);

    void Navigate(Type pageType);
}

public sealed class PageNavigator : IPageNavigator
{
    private NavigationView? _navigation;

    public void Attach(NavigationView navigation) => _navigation = navigation;

    public void Navigate(Type pageType) => _navigation?.Navigate(pageType);
}
