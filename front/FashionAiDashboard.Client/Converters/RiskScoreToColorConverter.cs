using System.Globalization;

namespace FashionAiDashboard.Client.Converters;

public class RiskScoreToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var score = value is double d ? d : 0;
        var key = score switch
        {
            < 0.2 => "RiskLevel1",
            < 0.4 => "RiskLevel2",
            < 0.6 => "RiskLevel3",
            < 0.8 => "RiskLevel4",
            _ => "RiskLevel5"
        };
        return Application.Current?.Resources[key];
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}