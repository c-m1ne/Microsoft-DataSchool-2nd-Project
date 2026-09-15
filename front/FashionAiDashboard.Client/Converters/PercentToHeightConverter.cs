using System.Globalization;

namespace FashionAiDashboard.Client.Converters;

public class PercentToHeightConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var percent = value is double d ? d : 0;
        return Math.Min(140, Math.Max(4, percent * 4));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}