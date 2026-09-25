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
// 위 ForecastPoint/CategoryErrorBar/SkuErrorItem은 카테고리·SKU 화면(설계서 8.2절 —
// 아직 실 데이터 없음, "참고로 표시하거나 숨김·나경 결정 예정")에서 계속 Mock으로 쓴다.
// 메인 차트·요약 카드는 아래 모델로 실제 /api/forecast/* 응답을 받는다.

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
