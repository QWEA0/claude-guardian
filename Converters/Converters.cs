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

/// <summary>百分比（0-100）转换为 Grid 星形列宽比例，配合第二列 * 使用形成进度条效果。</summary>
public sealed class PercentToRatioConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var percent = value is double d ? d : 0;
        var ratio = Math.Clamp(percent / 100.0, 0.0, 1.0);
        return new GridLength(ratio, GridUnitType.Star);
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
