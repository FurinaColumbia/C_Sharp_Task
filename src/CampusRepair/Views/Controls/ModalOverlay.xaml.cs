using System.Windows;
using System.Windows.Controls;

namespace CampusRepair.Views.Controls;

/// <summary>
/// 模态浮层：半透明遮罩 + 居中对话框面板。
/// 用于承载带复杂内容的页面（详情、编辑），由主窗口统一管理显示与关闭。
/// </summary>
public partial class ModalOverlay : UserControl
{
    public ModalOverlay()
    {
        InitializeComponent();
        CloseButton.Click += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);
        PreviewKeyDown += OnPreviewKeyDown;
    }

    /// <summary>用户通过右上角关闭按钮或 Esc 请求关闭。</summary>
    public event EventHandler? CloseRequested;

    public void SetContent(string title, UIElement? content)
    {
        TitleText.Text = title;
        ContentHost.Content = content;
    }

    private void OnPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            e.Handled = true;
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
