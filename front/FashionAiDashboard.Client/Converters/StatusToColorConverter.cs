using System.Globalization;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Converters;

public class StatusToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value switch
        {
            RecommendationStatus.Approved => "StatusApproved",
            RecommendationStatus.Rejected => "StatusRejected",
            _ => "StatusPending"
        };
        return Application.Current?.Resources[key];
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}