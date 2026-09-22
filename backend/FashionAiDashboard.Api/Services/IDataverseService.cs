using FashionAiDashboard.Api.Models;

namespace FashionAiDashboard.Api.Services;

public interface IDataverseService
{
    // ReorderRecommendation 테이블의 레코드를 조회해 DTO로 반환한다.
    // 필드 매핑은 ReorderRecommendationDto / ReorderStatus 참고 (2026-09-17 스키마 확정).
    Task<IReadOnlyList<ReorderRecommendationDto>> GetReorderRecommendationsAsync();

    // CollabHubPost 테이블(협업허브 게시판용 알림 로그)의 레코드를 조회해 DTO로 반환한다.
    // 필드 매핑은 CollabHubPostDto / CollabHubPostType 참고 (2026-09-18 스키마 확정).
    Task<IReadOnlyList<CollabHubPostDto>> GetCollabHubPostsAsync();
}
