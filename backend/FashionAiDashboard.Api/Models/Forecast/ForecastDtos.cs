namespace FashionAiDashboard.Api.Models.Forecast;

// 예측대조 탭 설계서 7절 API 응답 그대로. 필드명은 camelCase로 직렬화된다(ASP.NET Core 기본값).
public class ForecastComparePointDto
{
    public string Date { get; set; } = "";
    public int Actual { get; set; }
    public int? Predicted { get; set; }
    public int PredictedConst { get; set; }
    public string? Cutoff { get; set; }
    public string Period { get; set; } = "";
}

public class ForecastCompareResponseDto
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public List<ForecastComparePointDto> Points { get; set; } = new();
}

public class ForecastSummaryDto
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string Period { get; set; } = "";
    public double WeeklyMapeM2Plus { get; set; }
    public double WeeklyMapeConst { get; set; }
    public int AchievementRatePercent { get; set; }
    public string? LastCutoff { get; set; }
    public string? ActualUntil { get; set; }
}

public class ForecastRunDto
{
    public string RunId { get; set; } = "";
    public string Cutoff { get; set; } = "";
    public string Source { get; set; } = "";
    public double? BacktestWeekMape { get; set; }
}
