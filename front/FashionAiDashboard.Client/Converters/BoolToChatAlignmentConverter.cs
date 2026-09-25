using System.Globalization;

namespace FashionAiDashboard.Client.Converters;

// 데이터조회 탭 "정책 질문·채팅" 패널용 — IsUser=true면 오른쪽 정렬(내가 보낸 말풍선),
// false면 왼쪽 정렬(봇 답변 말풍선).
public class BoolToChatAlignmentConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? LayoutOptions.End : LayoutOptions.Start;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
