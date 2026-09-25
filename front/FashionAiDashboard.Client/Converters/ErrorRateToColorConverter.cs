using System.Globalization;

namespace FashionAiDashboard.Client.Converters;

// SKU별 오차율 표에서 오차율 크기에 따라 글자색을 다르게 — 5% 미만은 양호(초록),
// 10% 초과는 주의(주황), 그 사이는 기본색.
public class ErrorRateToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var rate = value is double d ? d : 0;
        var key = rate switch
        {
            < 5 => "StatusApproved",
            > 10 => "StatusPending",
            _ => "TextMuted"
        };
        return Application.Current?.Resources[key];
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
