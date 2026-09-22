using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionAiDashboard.Api.Models.Reorder;

// app.approval_decision — 승인/반려 처리 감사 로그(누가·언제·사유).
// reorder_recommendation에 대한 FK.
[Table("approval_decision", Schema = "app")]
public class ApprovalDecisionRecord
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("reorder_recommendation_id")]
    public int ReorderRecommendationId { get; set; }

    [Column("action")]
    public RecommendationStatus Action { get; set; }

    [Column("reason")]
    public string Reason { get; set; } = "";

    // 5장(MSAL 인증)이 붙기 전까지는 호출자 식별이 없어 "system"으로 고정.
    // 인증 연동 후에는 로그인한 사용자의 objectId/표시이름으로 교체해야 한다.
    [Column("decided_by")]
    public string DecidedBy { get; set; } = "system";

    [Column("decided_at")]
    public DateTime DecidedAt { get; set; }

    [ForeignKey(nameof(ReorderRecommendationId))]
    public ReorderRecommendationRecord? ReorderRecommendation { get; set; }
}
