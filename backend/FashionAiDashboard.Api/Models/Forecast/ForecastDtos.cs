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

// 카테고리별 예측대조(나경 설계서, 2026-09-27 추가) — v_forecast_category_daily 기반.
public class ForecastCategoryComparePointDto
{
    public string Date { get; set; } = "";
    public int Actual { get; set; }
    public int? Predicted { get; set; }
    public string? Cutoff { get; set; }
    public string Period { get; set; } = "";
}

public class ForecastCategoryCompareResponseDto
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string CategoryCode { get; set; } = "";
    // "전체 예측 × 카테고리 비중"으로 계산된 값이면 true — 프론트에서 "참고값"으로 표기한다.
    // category="전체"일 땐 원본 집계 예측 그대로라 false.
    public bool IsEstimated { get; set; }
    public List<ForecastCategoryComparePointDto> Points { get; set; } = new();
}

// 카테고리별 오차율 막대 그래프(나경 설계서, 2026-09-27 추가) — v_forecast_category_daily 기반.
// 선택 기간 전체를 합산한 단일 MAPE(카테고리당 값 1개)라 주간 평균인 요약 카드와는 계산 방식이 다르다.
public class ForecastCategoryErrorDto
{
    public string CategoryCode { get; set; } = "";
    public double ErrorRatePercent { get; set; }
}
