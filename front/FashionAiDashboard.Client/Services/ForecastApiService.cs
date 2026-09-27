using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

// 백엔드 ForecastController(예측대조 탭 설계서 7절)와 필드명을 맞춘 응답 모델.
internal class ForecastComparePointApiDto
{
    [JsonPropertyName("date")] public string Date { get; set; } = "";
    [JsonPropertyName("actual")] public int Actual { get; set; }
    [JsonPropertyName("predicted")] public int? Predicted { get; set; }
    [JsonPropertyName("predictedConst")] public int PredictedConst { get; set; }
    [JsonPropertyName("cutoff")] public string? Cutoff { get; set; }
    [JsonPropertyName("period")] public string Period { get; set; } = "";
}

internal class ForecastCompareApiResponse
{
    [JsonPropertyName("from")] public string From { get; set; } = "";
    [JsonPropertyName("to")] public string To { get; set; } = "";
    [JsonPropertyName("points")] public List<ForecastComparePointApiDto> Points { get; set; } = new();
}

internal class ForecastSummaryApiDto
{
    [JsonPropertyName("from")] public string From { get; set; } = "";
    [JsonPropertyName("to")] public string To { get; set; } = "";
    [JsonPropertyName("period")] public string Period { get; set; } = "";
    [JsonPropertyName("weeklyMapeM2Plus")] public double WeeklyMapeM2Plus { get; set; }
    [JsonPropertyName("weeklyMapeConst")] public double WeeklyMapeConst { get; set; }
    [JsonPropertyName("achievementRatePercent")] public int AchievementRatePercent { get; set; }
    [JsonPropertyName("lastCutoff")] public string? LastCutoff { get; set; }
    [JsonPropertyName("actualUntil")] public string? ActualUntil { get; set; }
}

internal class ForecastRunApiDto
{
    [JsonPropertyName("runId")] public string RunId { get; set; } = "";
    [JsonPropertyName("cutoff")] public string Cutoff { get; set; } = "";
    [JsonPropertyName("source")] public string Source { get; set; } = "";
    [JsonPropertyName("backtestWeekMape")] public double? BacktestWeekMape { get; set; }
}

// 카테고리별 예측대조(나경 설계서, 2026-09-27 추가) 응답 모델.
internal class ForecastCategoryComparePointApiDto
{
    [JsonPropertyName("date")] public string Date { get; set; } = "";
    [JsonPropertyName("actual")] public int Actual { get; set; }
    [JsonPropertyName("predicted")] public int? Predicted { get; set; }
    [JsonPropertyName("cutoff")] public string? Cutoff { get; set; }
    [JsonPropertyName("period")] public string Period { get; set; } = "";
}

internal class ForecastCategoryCompareApiResponse
{
    [JsonPropertyName("from")] public string From { get; set; } = "";
    [JsonPropertyName("to")] public string To { get; set; } = "";
    [JsonPropertyName("categoryCode")] public string CategoryCode { get; set; } = "";
    [JsonPropertyName("isEstimated")] public bool IsEstimated { get; set; }
    [JsonPropertyName("points")] public List<ForecastCategoryComparePointApiDto> Points { get; set; } = new();
}

internal class ForecastCategoryErrorApiDto
{
    [JsonPropertyName("categoryCode")] public string CategoryCode { get; set; } = "";
    [JsonPropertyName("errorRatePercent")] public double ErrorRatePercent { get; set; }
}

public class ForecastApiService : IForecastDataService
{
    private const string Screen = "예측대조";

    public async Task<List<ForecastComparePoint>> GetCompareAsync(DateTime from, DateTime to)
    {
        var url = $"/api/forecast/compare?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        try
        {
            var http = await SharedApiHttpClient.GetAsync("ForecastApiService");
            if (http is null) return new List<ForecastComparePoint>();

            var dto = await ApiCallLogService.TrackAsync(Screen, "GET", url,
                () => http.GetFromJsonAsync<ForecastCompareApiResponse>(url));
            return dto?.Points.Select(ToModel).ToList() ?? new List<ForecastComparePoint>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"[ForecastApiService] compare 조회 실패: {ex.Message}");
            return new List<ForecastComparePoint>();
        }
    }

    public async Task<ForecastSummary?> GetSummaryAsync(DateTime from, DateTime to)
    {
        var url = $"/api/forecast/summary?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        try
        {
            var http = await SharedApiHttpClient.GetAsync("ForecastApiService");
            if (http is null) return null;

            var dto = await ApiCallLogService.TrackAsync(Screen, "GET", url,
                () => http.GetFromJsonAsync<ForecastSummaryApiDto>(url));
            if (dto is null) return null;

            return new ForecastSummary
            {
                From = DateTime.Parse(dto.From),
                To = DateTime.Parse(dto.To),
                Period = dto.Period,
                WeeklyMapeM2Plus = dto.WeeklyMapeM2Plus,
                WeeklyMapeConst = dto.WeeklyMapeConst,
                AchievementRatePercent = dto.AchievementRatePercent,
                LastCutoff = string.IsNullOrEmpty(dto.LastCutoff) ? null : DateTime.Parse(dto.LastCutoff),
                ActualUntil = string.IsNullOrEmpty(dto.ActualUntil) ? null : DateTime.Parse(dto.ActualUntil)
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"[ForecastApiService] summary 조회 실패: {ex.Message}");
            return null;
        }
    }

    public async Task<List<ForecastRunInfo>> GetRunsAsync()
    {
        const string url = "/api/forecast/runs";
        try
        {
            var http = await SharedApiHttpClient.GetAsync("ForecastApiService");
            if (http is null) return new List<ForecastRunInfo>();

            var dtos = await ApiCallLogService.TrackAsync(Screen, "GET", url,
                () => http.GetFromJsonAsync<List<ForecastRunApiDto>>(url));
            return dtos?.Select(d => new ForecastRunInfo
            {
                RunId = d.RunId,
                Cutoff = DateTime.Parse(d.Cutoff),
                Source = d.Source,
                BacktestWeekMape = d.BacktestWeekMape
            }).ToList() ?? new List<ForecastRunInfo>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"[ForecastApiService] runs 조회 실패: {ex.Message}");
            return new List<ForecastRunInfo>();
        }
    }

    public async Task<ForecastCategoryCompareResult?> GetCategoryCompareAsync(DateTime from, DateTime to, string categoryCode)
    {
        var url = $"/api/forecast/category-compare?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&category={Uri.EscapeDataString(categoryCode)}";
        try
        {
            var http = await SharedApiHttpClient.GetAsync("ForecastApiService");
            if (http is null) return null;

            var dto = await ApiCallLogService.TrackAsync(Screen, "GET", url,
                () => http.GetFromJsonAsync<ForecastCategoryCompareApiResponse>(url));
            if (dto is null) return null;

            return new ForecastCategoryCompareResult
            {
                CategoryCode = dto.CategoryCode,
                IsEstimated = dto.IsEstimated,
                Points = dto.Points.Select(p => new ForecastCategoryComparePoint
                {
                    Date = DateTime.Parse(p.Date),
                    Actual = p.Actual,
                    Predicted = p.Predicted,
                    Cutoff = string.IsNullOrEmpty(p.Cutoff) ? null : DateTime.Parse(p.Cutoff),
                    Period = p.Period
                }).ToList()
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"[ForecastApiService] category-compare 조회 실패: {ex.Message}");
            return null;
        }
    }

    public async Task<List<ForecastCategoryErrorRate>> GetCategoryErrorSummaryAsync(DateTime from, DateTime to)
    {
        var url = $"/api/forecast/category-error-summary?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        try
        {
            var http = await SharedApiHttpClient.GetAsync("ForecastApiService");
            if (http is null) return new List<ForecastCategoryErrorRate>();

            var dtos = await ApiCallLogService.TrackAsync(Screen, "GET", url,
                () => http.GetFromJsonAsync<List<ForecastCategoryErrorApiDto>>(url));
            return dtos?.Select(d => new ForecastCategoryErrorRate
            {
                CategoryCode = d.CategoryCode,
                ErrorRatePercent = d.ErrorRatePercent
            }).ToList() ?? new List<ForecastCategoryErrorRate>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"[ForecastApiService] category-error-summary 조회 실패: {ex.Message}");
            return new List<ForecastCategoryErrorRate>();
        }
    }

        private static ForecastComparePoint ToModel(ForecastComparePointApiDto dto) => new()
    {
        Date = DateTime.Parse(dto.Date),
        Actual = dto.Actual,
        Predicted = dto.Predicted,
        PredictedConst = dto.PredictedConst,
        Cutoff = string.IsNullOrEmpty(dto.Cutoff) ? null : DateTime.Parse(dto.Cutoff),
        Period = dto.Period
    };
}
