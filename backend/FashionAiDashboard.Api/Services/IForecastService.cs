using FashionAiDashboard.Api.Models.Forecast;

namespace FashionAiDashboard.Api.Services;

public interface IForecastService
{
    Task<ForecastCompareResponseDto> GetCompareAsync(DateTime from, DateTime to);
    Task<ForecastSummaryDto> GetSummaryAsync(DateTime from, DateTime to);
    Task<List<ForecastRunDto>> GetRunsAsync();
    Task<ForecastCategoryCompareResponseDto> GetCategoryCompareAsync(DateTime from, DateTime to, string categoryCode);
    Task<List<ForecastCategoryErrorDto>> GetCategoryErrorSummaryAsync(DateTime from, DateTime to);
}
