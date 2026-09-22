using FashionAiDashboard.Api.Models.Reorder;

namespace FashionAiDashboard.Api.Services;

public interface IReorderService
{
    Task<List<ReorderRecommendationDto>> GetAllAsync();
    Task<ReorderRecommendationDto?> GetByIdAsync(int id);
    Task<ReorderRecommendationDto?> ApproveAsync(int id, string decidedBy);
    Task<ReorderRecommendationDto?> RejectAsync(int id, string reason, string decidedBy);

    // app.reorder_recommendation을 dbo(inventory/sku/product/order_item) 기준으로
    // 다시 계산해서 채워 넣는다. 예약 배치가 아직 없어서(4.4절 보류) 지금은
    // 관리자가 필요할 때 수동으로 호출하는 형태로 둔다.
    Task<int> RecalculateAsync();
}
