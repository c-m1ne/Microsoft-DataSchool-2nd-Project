namespace FashionAiDashboard.Api.Models;

// 프론트엔드로 나가는 응답 전용 모델 — CollabHubPostResponse와 같은 이유로 분리했다.
// ReorderRecommendationDto는 [JsonPropertyName("cr65a_sku_code")] 등 Dataverse 원본
// 컬럼명이 붙어있어서, 그대로 Ok(items)로 응답하면 "cr65a_sku_code" 같은 이름 그대로
// 나가버린다(System.Text.Json은 JsonPropertyName이 있으면 직렬화 때도 camelCase 정책을
// 무시하고 그 이름을 그대로 쓴다). 프론트(DataverseReorderRecommendationApiDto)는
// "skuCode"/"status" 같은 camelCase 이름을 기대하므로, 응답 직전에 이 DTO로 매핑해서
// 순수 C# 프로퍼티 이름 기준 camelCase로 내려가게 한다.
public class ReorderRecommendationResponse
{
    public Guid Id { get; set; }
    public string? SkuCode { get; set; }
    public int? PredictedDemand { get; set; }
    public int? RecommendedQty { get; set; }
    public int? RiskScore { get; set; }
    public ReorderStatus Status { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public string? RejectionReason { get; set; }
    public bool AutoDecided { get; set; }
    public bool AutoDecidable { get; set; }

    public static ReorderRecommendationResponse FromDto(ReorderRecommendationDto dto) => new()
    {
        Id = dto.Id,
        SkuCode = dto.SkuCode,
        PredictedDemand = dto.PredictedDemand,
        RecommendedQty = dto.RecommendedQty,
        RiskScore = dto.RiskScore,
        Status = dto.Status,
        CreatedAt = dto.CreatedAt,
        ResolvedAt = dto.ResolvedAt,
        ApprovedBy = dto.ApprovedBy,
        RejectionReason = dto.RejectionReason,
        AutoDecided = dto.AutoDecided,
        AutoDecidable = dto.AutoDecidable
    };
}
