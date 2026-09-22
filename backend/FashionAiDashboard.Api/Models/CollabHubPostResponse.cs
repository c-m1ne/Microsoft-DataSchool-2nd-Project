namespace FashionAiDashboard.Api.Models;

// 프론트엔드로 나가는 응답 전용 모델.
//
// CollabHubPostDto는 Dataverse 원시 OData 응답을 받기 위해 [JsonPropertyName("cr65a_message")]
// 같은 Dataverse 컬럼명을 붙여뒀는데, System.Text.Json은 JsonPropertyName이 있으면
// 직렬화(응답 내보낼 때)에도 그 이름을 "그대로" 쓴다 — camelCase 정책이 적용 안 되고
// "cr65a_message" 그대로 나가버린다. 그런데 프론트(CollabHubPostApiDto)는 "message",
// "postType" 같은 camelCase 이름을 기대하고 있어서, 값이 전부 매칭 안 되고 기본값
// (PostType="Approved", Message=null 등)으로 남는 버그가 있었다.
// 그래서 응답 직전에 이 DTO로 한 번 더 매핑해서, Dataverse 필드명이 아니라
// 순수 C# 프로퍼티 이름 기준 camelCase(id, message, postType...)로 내려가게 한다.
public class CollabHubPostResponse
{
    public Guid Id { get; set; }
    public string? Message { get; set; }
    public CollabHubPostType PostType { get; set; }
    public string? RelatedSkuCode { get; set; }
    public string? RelatedRecordId { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? CreatedAt { get; set; }

    public static CollabHubPostResponse FromDto(CollabHubPostDto dto) => new()
    {
        Id = dto.Id,
        Message = dto.Message,
        PostType = dto.PostType,
        RelatedSkuCode = dto.RelatedSkuCode,
        RelatedRecordId = dto.RelatedRecordId,
        ApprovedBy = dto.ApprovedBy,
        CreatedAt = dto.CreatedAt
    };
}
