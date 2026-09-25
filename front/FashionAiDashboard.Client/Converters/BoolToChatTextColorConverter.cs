using System.Globalization;

namespace FashionAiDashboard.Client.Converters;

// 말풍선 안 글씨색 — 내가 보낸 말풍선(Accent 배경)은 흰 글씨, 봇 답변(Surface 배경)은 기본 글씨색.
public class BoolToChatTextColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? Colors.White : Application.Current?.Resources["TextPrimary"];

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
