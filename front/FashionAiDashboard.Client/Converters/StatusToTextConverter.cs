using System.Globalization;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Converters;

public class StatusToTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value switch
        {
            RecommendationStatus.Approved => "승인",
            RecommendationStatus.Rejected => "반려",
            _ => "대기"
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}