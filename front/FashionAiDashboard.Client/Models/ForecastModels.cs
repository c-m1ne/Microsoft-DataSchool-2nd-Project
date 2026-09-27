namespace FashionAiDashboard.Client.Models;

public class ForecastPoint
{
    public DateTime Date { get; set; }
    public string CategoryCode { get; set; } = "";
    public int Actual { get; set; }
    public int Predicted { get; set; }
}

public class SkuErrorItem
{
    public string SkuCode { get; set; } = "";
    public string StyleName { get; set; } = "";
    public string CategoryCode { get; set; } = "";
    public int Actual { get; set; }
    public int Predicted { get; set; }
    public double ErrorRatePercent { get; set; }
}

public class CategoryErrorBar
{
    public string CategoryCode { get; set; } = "";
    public double ErrorRatePercent { get; set; }
    public double? ThresholdPercent { get; set; }
}

// ===== 여기부터 실제 백엔드 연동용 (예측대조 탭 설계서, 2026-09-25) =====
// 위 ForecastPoint/CategoryErrorBar/SkuErrorItem은 카테고리 오차율 막대 · SKU 표(설계서
// 8.2절)에서 계속 Mock으로 쓴다. 메인 차트·요약 카드는 아래 모델로 실제 /api/forecast/*
// 응답을 받는다.

public class ForecastComparePoint
{
    public DateTime Date { get; set; }
    public int Actual { get; set; }
    public int? Predicted { get; set; }
    public int PredictedConst { get; set; }
    public DateTime? Cutoff { get; set; }
    public string Period { get; set; } = "";
}

public class ForecastSummary
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public string Period { get; set; } = "";
    public double WeeklyMapeM2Plus { get; set; }
    public double WeeklyMapeConst { get; set; }
    public int AchievementRatePercent { get; set; }
    public DateTime? LastCutoff { get; set; }
    public DateTime? ActualUntil { get; set; }
}

public class ForecastRunInfo
{
    public string RunId { get; set; } = "";
    public DateTime Cutoff { get; set; }
    public string Source { get; set; } = "";
    public double? BacktestWeekMape { get; set; }
}

// 카테고리별 예측대조(나경 설계서, 2026-09-27 추가) — /api/forecast/category-compare 응답.
public class ForecastCategoryComparePoint
{
    public DateTime Date { get; set; }
    public int Actual { get; set; }
    public int? Predicted { get; set; }
    public DateTime? Cutoff { get; set; }
    public string Period { get; set; } = "";
}

public class ForecastCategoryCompareResult
{
    public string CategoryCode { get; set; } = "";
    // true면 "전체 예측 × 카테고리 비중"으로 계산된 참고값 — 화면에 "참고값" 표기 필요.
    public bool IsEstimated { get; set; }
    public List<ForecastCategoryComparePoint> Points { get; set; } = new();
}

// 카테고리별 오차율 막대 그래프(나경 설계서, 2026-09-27 추가) — /api/forecast/category-error-summary 응답.
public class ForecastCategoryErrorRate
{
    public string CategoryCode { get; set; } = "";
    public double ErrorRatePercent { get; set; }
}
