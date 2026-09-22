namespace FashionAiDashboard.Client.Models;

// Dataverse ReorderRecommendation 테이블 기반 데이터 — 백엔드 DataverseController
// (/api/dataverse/reorder-recommendations)가 내려주는 필드와 1:1로 맞춘 모델.
// 기존 SQL 기반 ReorderRecommendation(Models/ReorderRecommendation.cs)과는 완전히 별개의
// 데이터 소스이며, 스타일명/카테고리/색상/사이즈/인기도 같은 필드는 Dataverse 쪽엔 없다.
//
// 승인/반려는 Teams 카드 + Power Automate가 Dataverse에 직접 기록하는 구조로 확정되어
// (나경님 자동화), 이 모델을 쓰는 화면에서는 승인/반려 액션을 만들지 않고 조회만 한다.
public class DataverseReorderRecommendation
{
    public Guid Id { get; set; }
    public string SkuCode { get; set; } = "";
    public int? PredictedDemand { get; set; }
    public int? RecommendedQty { get; set; }
    public int? RiskScore { get; set; }
    public RecommendationStatus Status { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public string? RejectionReason { get; set; }
}
