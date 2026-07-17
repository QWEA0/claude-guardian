using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using ClaudeGuardian.Models;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;

namespace ClaudeGuardian.Converters;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class StaleToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not ProcessInfo p) return Brushes.Transparent;
        if (p.IsStaleCandidate) return new SolidColorBrush(Color.FromArgb(0x33, 0xFF, 0x45, 0x3A));
        return new SolidColorBrush(Color.FromArgb(0x0F, 0xFF, 0xFF, 0xFF));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class StaleDotConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not ProcessInfo p) return Brushes.Gray;
        if (p.IsStaleCandidate) return new SolidColorBrush(Color.FromRgb(0xFF, 0x45, 0x3A));
        if (p.IsIdle) return new SolidColorBrush(Color.FromRgb(0xFF, 0x9F, 0x0A));
        return new SolidColorBrush(Color.FromRgb(0x30, 0xD1, 0x58));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class MemoryHeatConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var mb = value is double d ? d : 0;
        if (mb >= 300) return new SolidColorBrush(Color.FromRgb(0xFF, 0x45, 0x3A));
        if (mb >= 120) return new SolidColorBrush(Color.FromRgb(0xFF, 0x9F, 0x0A));
        return new SolidColorBrush(Color.FromRgb(0xEB, 0xEB, 0xF5));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// 百分比（0-100）转换为 Grid 星形列宽比例。
/// 两列 Star 权重的实际占比是"该列权重 / 两列权重之和"，不是"该列权重本身"——
/// 之前第一列用 0~1 的 ratio、第二列固定 1*，导致 90% 用量只渲染出约 47% 的视觉宽度。
/// 这里让两列权重之和恒为 100，第一列直接取 percent，第二列取 100-percent（见 InversePercentToRatioConverter），
/// 这样"该列权重/权重之和"就精确等于 percent/100。
/// </summary>
public sealed class PercentToRatioConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var percent = value is double d ? d : 0;
        var clamped = Math.Clamp(percent, 0.0, 100.0);
        return new GridLength(clamped, GridUnitType.Star);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>与 PercentToRatioConverter 配套使用，用于进度条的剩余（空白）部分列宽。</summary>
public sealed class InversePercentToRatioConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var percent = value is double d ? d : 0;
        var clamped = Math.Clamp(percent, 0.0, 100.0);
        return new GridLength(100.0 - clamped, GridUnitType.Star);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var count = value is int i ? i : 0;
        return count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
