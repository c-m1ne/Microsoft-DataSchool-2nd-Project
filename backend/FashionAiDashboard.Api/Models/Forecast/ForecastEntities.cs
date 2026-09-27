using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace FashionAiDashboard.Api.Models.Forecast;

// 예측대조 탭 설계서(나경, 2026-09-25) 5절 테이블 그대로 매핑.
// 이 테이블들은 나경님 스크립트가 이미 Azure SQL에 만들어 놓은 것이라(app 스키마 아님, 기존
// orders/inventory와 같은 dbo) 이 앱이 CREATE/ALTER/DROP 하지 않도록 읽기 전용으로만 매핑한다.
[Table("forecast_run")]
public class ForecastRunRecord
{
    [Key]
    [Column("run_id")]
    public string RunId { get; set; } = "";

    [Column("cutoff")]
    public DateTime Cutoff { get; set; }

    [Column("model")]
    public string Model { get; set; } = "";

    [Column("source")]
    public string Source { get; set; } = "";

    [Column("backtest_week_mape")]
    public double? BacktestWeekMape { get; set; }

    [Column("mlflow_run_id")]
    public string? MlflowRunId { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }
}

[Table("forecast_daily")]
public class ForecastDailyRecord
{
    // 복합키(run_id, forecast_date) — [Key] 두 개로는 EF Core가 인식 못 해서
    // (design-time에 "multiple properties with [Key]" 에러) FashionAiDbContext.OnModelCreating의
    // HasKey(...)로 대신 지정한다. 여기 프로퍼티엔 [Key]를 붙이지 않는다.
    [Column("run_id")]
    public string RunId { get; set; } = "";

    [Column("forecast_date")]
    public DateTime ForecastDate { get; set; }

    [Column("yhat")]
    public int Yhat { get; set; }

    [Column("yhat_lo")]
    public int? YhatLo { get; set; }

    [Column("yhat_hi")]
    public int? YhatHi { get; set; }
}

// v_actual_daily 뷰 — 날짜 × SKU 실측(정답지 + 주문 테이블 합본). 키가 없는 뷰라 HasNoKey로 매핑.
[Keyless]
public class VActualDailyRow
{
    [Column("sales_date")]
    public DateTime SalesDate { get; set; }

    [Column("sku_code")]
    public string SkuCode { get; set; } = "";

    [Column("qty")]
    public int Qty { get; set; }

    [Column("source")]
    public string Source { get; set; } = "";
}

// v_forecast_category_daily 뷰 — 날짜 × 카테고리 예측/실측(나경 설계서, 2026-09-27 추가).
// "전체 예측 × 재학습 시점 카테고리 비중"으로 계산된 값이라 앱에서는 "참고값"으로 표시한다.
// 검증 구간(8/21~9/20)도 같은 방식으로 백필되어 있음 — 뷰 안에서 나경님이 이미 채워둔 것.
[Keyless]
public class VForecastCategoryDailyRow
{
    [Column("sales_date")]
    public DateTime SalesDate { get; set; }

    [Column("category_code")]
    public string CategoryCode { get; set; } = "";

    [Column("actual")]
    public int Actual { get; set; }

    [Column("predicted")]
    public int Predicted { get; set; }

    [Column("cutoff")]
    public DateTime Cutoff { get; set; }

    [Column("run_id")]
    public string RunId { get; set; } = "";
}

// v_forecast_sku_daily 뷰 — 날짜 × SKU 예측/실측. 지금은 매핑만 해두고(향후 SKU 표를 실데이터로
// 바꿀 때 쓰려고) 예측대조 화면에서는 아직 쓰지 않는다. predicted가 float인 점 주의 — 카테고리
// 뷰와 달리 SKU 단위 비중 계산이라 소수가 남는다.
[Keyless]
public class VForecastSkuDailyRow
{
    [Column("sales_date")]
    public DateTime SalesDate { get; set; }

    [Column("sku_code")]
    public string SkuCode { get; set; } = "";

    [Column("category_code")]
    public string CategoryCode { get; set; } = "";

    [Column("style_name")]
    public string StyleName { get; set; } = "";

    [Column("predicted")]
    public double Predicted { get; set; }

    [Column("actual")]
    public int Actual { get; set; }

    [Column("cutoff")]
    public DateTime Cutoff { get; set; }

    [Column("run_id")]
    public string RunId { get; set; } = "";
}
