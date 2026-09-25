using System.Globalization;

namespace FashionAiDashboard.Client.Converters;

// IsUser=true(내가 보낸 말풍선)면 Accent 색, false(봇 답변)면 Surface 색.
public class BoolToChatBubbleColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Application.Current?.Resources[value is true ? "Accent" : "Surface"];

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
