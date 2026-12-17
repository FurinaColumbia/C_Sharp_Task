namespace CampusRepair.Presentation;

/// <summary>保存文件位置选择，由前端负责。</summary>
public interface IFileDialogService
{
    /// <summary>返回用户选择的路径；取消时返回 null。</summary>
    string? AskSavePath(string suggestedFileName, string filter);
}

public sealed class FileDialogService : IFileDialogService
{
    public string? AskSavePath(string suggestedFileName, string filter)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = suggestedFileName,
            Filter = filter,
            DefaultExt = ".csv",
            AddExtension = true,
            // 覆盖已有文件前必须由用户确认。
            OverwritePrompt = true
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
