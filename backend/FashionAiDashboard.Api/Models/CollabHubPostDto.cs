using System.Text.Json.Serialization;

namespace FashionAiDashboard.Api.Models;

// Dataverse CollabHubPost 테이블의 원시 OData 응답을 프론트에서 쓰기 좋게 정리한 DTO.
// 컬럼 로직 이름은 2026-09-18 make.powerapps.com 테이블/열 화면에서 직접 확인 완료.
// ReorderRecommendation 때와 달리 표시 이름을 언더스코어 없이 입력해서, Dataverse가
// 자동으로 붙여쓴 소문자 로직 이름(cr65a_approvedby 등)을 생성했다 — cr65a_sku_code처럼
// 언더스코어가 들어가지 않으니 주의.
public class CollabHubPostDto
{
    [JsonPropertyName("cr65a_collabhubpostid")]
    public Guid Id { get; set; }

    [JsonPropertyName("cr65a_message")]
    public string? Message { get; set; }

    [JsonPropertyName("cr65a_posttype")]
    public CollabHubPostType PostType { get; set; }

    [JsonPropertyName("cr65a_relatedskucode")]
    public string? RelatedSkuCode { get; set; }

    [JsonPropertyName("cr65a_relatedrecordid")]
    public string? RelatedRecordId { get; set; }

    [JsonPropertyName("cr65a_approvedby")]
    public string? ApprovedBy { get; set; }

    // 시스템 기본 제공 컬럼(createdon) 그대로 사용 — 별도 cr65a_ 컬럼을 만들지 않았다.
    [JsonPropertyName("createdon")]
    public DateTime? CreatedAt { get; set; }
}
