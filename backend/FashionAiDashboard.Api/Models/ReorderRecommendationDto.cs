using System.Text.Json.Serialization;

namespace FashionAiDashboard.Api.Models;

// Dataverse ReorderRecommendation 테이블의 원시 OData 응답을 프론트에서 쓰기 좋게 정리한 DTO.
// cr65a_ 접두사가 붙은 Dataverse 내부 필드명을 그대로 노출하지 않고 실제로 쓰는 필드만 골라 매핑한다.
// JsonPropertyName은 Dataverse Web API(OData) 응답의 원본 필드명과 짝을 맞추기 위한 것 —
// System.Text.Json이 이 이름 기준으로 역직렬화한다.
public class ReorderRecommendationDto
{
    [JsonPropertyName("cr65a_reorderrecommendationid")]
    public Guid Id { get; set; }

    [JsonPropertyName("cr65a_sku_code")]
    public string? SkuCode { get; set; }

    [JsonPropertyName("cr65a_predicted_demand")]
    public int? PredictedDemand { get; set; }

    [JsonPropertyName("cr65a_recommended_qty")]
    public int? RecommendedQty { get; set; }

    [JsonPropertyName("cr65a_risk_score")]
    public int? RiskScore { get; set; }

    // System.Text.Json은 JSON 숫자값을 enum의 기본값(정수)으로 바로 매핑해준다.
    // (ReorderStatus.Approved = 941380001 처럼 실제 값이 그대로 일치해야 함)
    [JsonPropertyName("cr65a_status")]
    public ReorderStatus Status { get; set; }

    [JsonPropertyName("cr65a_created_at")]
    public DateTime? CreatedAt { get; set; }

    [JsonPropertyName("cr65a_resolved_at")]
    public DateTime? ResolvedAt { get; set; }

    [JsonPropertyName("cr65a_approved_by")]
    public string? ApprovedBy { get; set; }

    [JsonPropertyName("cr65a_rejection_reason")]
    public string? RejectionReason { get; set; }

    [JsonPropertyName("cr65a_auto_decided")]
    public bool AutoDecided { get; set; }

    [JsonPropertyName("cr65a_auto_decidable")]
    public bool AutoDecidable { get; set; }
}
