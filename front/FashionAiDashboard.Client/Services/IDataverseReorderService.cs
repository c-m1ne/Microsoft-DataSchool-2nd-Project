using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

// Dataverse ReorderRecommendation 조회 전용 인터페이스.
// 승인/반려는 Teams 카드 + Power Automate가 Dataverse에 직접 기록하므로
// 여기엔 ApproveAsync/RejectAsync 같은 쓰기 메서드를 두지 않는다 (IReorderDataService와 차이점).
public interface IDataverseReorderService
{
    Task<List<DataverseReorderRecommendation>> GetReorderRecommendationsAsync();
}
