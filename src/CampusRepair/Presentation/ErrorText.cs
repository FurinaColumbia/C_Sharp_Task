using System.IO;
using Microsoft.EntityFrameworkCore;

namespace CampusRepair.Presentation;

/// <summary>把后端异常转换为面向用户的明确提示，不吞掉失败。</summary>
public static class ErrorText
{
    public static string Describe(Exception exception) => exception switch
    {
        ArgumentException => exception.Message,
        KeyNotFoundException => "该报修单不存在或已被删除。",
        InvalidOperationException => exception.Message,
        DbUpdateConcurrencyException => "该记录已被其他人修改，请刷新后重试。",
        DbUpdateException => "数据库写入失败，请稍后重试。",
        IOException => "文件读写失败，请检查保存位置和权限。",
        OperationCanceledException => "操作已取消。",
        _ => $"操作失败：{exception.Message}"
    };
}
