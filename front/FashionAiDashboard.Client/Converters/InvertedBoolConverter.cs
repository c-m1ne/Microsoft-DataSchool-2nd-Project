using System.Globalization;

namespace FashionAiDashboard.Client.Converters;

// bool을 반전시켜 바인딩하는 범용 컨버터. IsLoading 같은 상태값을 IsEnabled에
// 그대로 반대로 걸 때(로딩 중엔 버튼 비활성화) 쓴다.
public class InvertedBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b && !b;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b && !b;
}
