using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionAiDashboard.Api.Models.Reorder;

public enum RecommendationStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

// app.reorder_recommendation — 승인이력 화면의 발주추천 목록.
// 백엔드 기획서 4.2절: "배치로 미리 계산해 적재" 테이블.
// 지금 단계에서는 예약된 배치 대신 ReorderController의
// POST /api/reorder/recalculate 를 수동으로 호출해서 채운다.
[Table("reorder_recommendation", Schema = "app")]
public class ReorderRecommendationRecord
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("sku_code")]
    public string SkuCode { get; set; } = "";

    [Column("category_code")]
    public string CategoryCode { get; set; } = "";

    [Column("color_code")]
    public string ColorCode { get; set; } = "";

    [Column("size")]
    public string Size { get; set; } = "";

    [Column("popularity_tier")]
    public string PopularityTier { get; set; } = "";

    [Column("stock_urgency")]
    public double StockUrgency { get; set; }

    [Column("popularity_weight")]
    public double PopularityWeight { get; set; }

    [Column("risk_score")]
    public double RiskScore { get; set; }

    [Column("predicted_demand")]
    public int PredictedDemand { get; set; }

    [Column("recommended_qty")]
    public int RecommendedQty { get; set; }

    [Column("available_qty")]
    public int AvailableQty { get; set; }

    [Column("reserved_qty")]
    public int ReservedQty { get; set; }

    [Column("safety_stock")]
    public int SafetyStock { get; set; }

    [Column("reorder_point")]
    public int ReorderPoint { get; set; }

    [Column("status")]
    public RecommendationStatus Status { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("decided_at")]
    public DateTime? DecidedAt { get; set; }

    public ICollection<ApprovalDecisionRecord> Decisions { get; set; } = new List<ApprovalDecisionRecord>();
}
