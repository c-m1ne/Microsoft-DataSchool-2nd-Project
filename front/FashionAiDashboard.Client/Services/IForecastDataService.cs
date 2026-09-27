using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

public interface IForecastDataService
{
    Task<List<ForecastComparePoint>> GetCompareAsync(DateTime from, DateTime to);
    Task<ForecastSummary?> GetSummaryAsync(DateTime from, DateTime to);
    Task<List<ForecastRunInfo>> GetRunsAsync();
    Task<ForecastCategoryCompareResult?> GetCategoryCompareAsync(DateTime from, DateTime to, string categoryCode);
    Task<List<ForecastCategoryErrorRate>> GetCategoryErrorSummaryAsync(DateTime from, DateTime to);
}
