using System.Globalization;

namespace FashionAiDashboard.Client.Converters;

// IsUser=true(내가 보낸 말풍선)면 Accent 색(핑크), false(봇 답변)면 ChatBotBubble 색(검정 계열).
// 예전엔 false일 때 카드 배경과 동일한 Surface를 써서 답변에 말풍선이 아예 안 보였다 (2026-09-27 수정).
public class BoolToChatBubbleColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Application.Current?.Resources[value is true ? "Accent" : "ChatBotBubble"];

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
