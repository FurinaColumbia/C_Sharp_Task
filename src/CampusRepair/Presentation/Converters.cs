using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using CampusRepair.Models;
using CampusRepair.Models.Enums;
using CampusRepair.Services.Contracts;
using Wpf.Ui.Controls;

namespace CampusRepair.Presentation;

/// <summary>状态 → 显示文案。</summary>
public sealed class StatusTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is RepairStatus status ? DisplayText.Status(status) : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>优先级 → 显示文案。</summary>
public sealed class PriorityTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is RepairPriority priority ? DisplayText.Priority(priority) : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>状态 → 标签外观颜色。</summary>
public sealed class StatusAppearanceConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        RepairStatus.Pending => ControlAppearance.Caution,
        RepairStatus.InProgress => ControlAppearance.Info,
        RepairStatus.Completed => ControlAppearance.Success,
        _ => ControlAppearance.Secondary
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>优先级 → 标签外观颜色。</summary>
public sealed class PriorityAppearanceConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        RepairPriority.High => ControlAppearance.Danger,
        RepairPriority.Medium => ControlAppearance.Caution,
        _ => ControlAppearance.Secondary
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>状态历史 → “来源 → 目标”描述。</summary>
public sealed class StatusTransitionConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is RepairStatusHistory history
            ? DisplayText.Transition(history.FromStatus, history.ToStatus)
            : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>UTC 时间 → 本地时间显示。数据库统一存储 UTC。</summary>
public sealed class UtcToLocalConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is DateTime utc
            ? (utc.Kind == DateTimeKind.Utc ? utc.ToLocalTime() : utc).ToString("yyyy-MM-dd HH:mm", culture)
            : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>比例（0~1）→ 星号列宽，使柱形和分段条随容器宽度自适应。</summary>
public sealed class RatioToStarConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double ratio = value is double d && !double.IsNaN(d) ? Math.Clamp(d, 0d, 1d) : 0d;
        return new GridLength(ratio, GridUnitType.Star);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>剩余比例（1 - 比例）→ 星号列宽。</summary>
public sealed class RatioToRemainderConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double ratio = value is double d && !double.IsNaN(d) ? Math.Clamp(d, 0d, 1d) : 0d;
        return new GridLength(1d - ratio, GridUnitType.Star);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>资源键名 → 主题画刷，主题切换后自动跟随。</summary>
public sealed class BrushKeyConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string key || string.IsNullOrWhiteSpace(key))
            return null;
        return Application.Current?.TryFindResource(key) as Brush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>布尔值 → 可见性；parameter 为 "invert" 时取反。</summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool flag = value is bool b && b;
        if (string.Equals(parameter as string, "invert", StringComparison.OrdinalIgnoreCase))
            flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>文本是否为空 → 可见性，用于内联错误提示。</summary>
public sealed class StringToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>对象是否为 null → 可见性；parameter 为 "invert" 时取反。</summary>
public sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool hasValue = value is not null;
        if (string.Equals(parameter as string, "invert", StringComparison.OrdinalIgnoreCase))
            hasValue = !hasValue;
        return hasValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>
/// 集合元素数量 → 可见性。默认数量为 0 时可见（空状态提示）；
/// parameter 为 "invert" 时数量大于 0 才可见。
/// </summary>
public sealed class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        int count = value is int i ? i : 0;
        bool visible = string.Equals(parameter as string, "invert", StringComparison.OrdinalIgnoreCase)
            ? count > 0
            : count == 0;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>布尔值取反，用于在忙碌期间禁用按钮。</summary>
public sealed class InverseBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is not bool b || !b;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>
/// 选项是否被选中 → 按钮外观。values[0] 为当前项，values[1] 为选中项。
/// </summary>
public sealed class OptionSelectionAppearanceConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        bool selected = values.Length >= 2 && values[0] is not null && Equals(values[0], values[1]);
        return selected ? ControlAppearance.Primary : ControlAppearance.Secondary;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>布尔值 → 按钮外观（选中为强调色）。</summary>
public sealed class BoolToAppearanceConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b && b ? ControlAppearance.Primary : ControlAppearance.Secondary;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
