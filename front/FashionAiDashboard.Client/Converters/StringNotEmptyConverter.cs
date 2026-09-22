using System.Globalization;

namespace FashionAiDashboard.Client.Converters;

// 문자열이 비어있지 않을 때만 true — 반려 사유처럼 "값이 있을 때만 그 영역을 보여주는"
// IsVisible 바인딩에 범용으로 쓴다.
public class StringNotEmptyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string s && !string.IsNullOrWhiteSpace(s);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
