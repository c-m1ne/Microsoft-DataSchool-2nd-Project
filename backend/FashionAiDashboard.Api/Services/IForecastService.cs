using FashionAiDashboard.Api.Models.Forecast;

namespace FashionAiDashboard.Api.Services;

public interface IForecastService
{
    Task<ForecastCompareResponseDto> GetCompareAsync(DateTime from, DateTime to);
    Task<ForecastSummaryDto> GetSummaryAsync(DateTime from, DateTime to);
    Task<List<ForecastRunDto>> GetRunsAsync();
}
