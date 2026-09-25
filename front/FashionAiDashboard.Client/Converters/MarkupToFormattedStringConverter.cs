using System.Globalization;
using FashionAiDashboard.Client.Helpers;

namespace FashionAiDashboard.Client.Converters;

// "**강조**"/"§§링크§§" 마크업 문자열을 Label.FormattedText용 FormattedString으로 변환.
// 기본 글자색은 TextPrimary(흰색 계열) — 채팅 말풍선 배경이 아닌, 일반 카드 위 텍스트에 사용.
public class MarkupToFormattedStringConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var defaultColor = (Color?)Application.Current?.Resources["TextPrimary"] ?? Colors.White;
        return FormattedTextHelper.Parse(value as string, defaultColor);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
