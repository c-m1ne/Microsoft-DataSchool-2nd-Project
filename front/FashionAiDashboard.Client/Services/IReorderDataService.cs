using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

public interface IReorderDataService
{
    Task<List<ReorderRecommendation>> GetReorderRecommendationsAsync();
    Task<ReorderRecommendation?> ApproveAsync(int id);
    Task<ReorderRecommendation?> RejectAsync(int id, string reason);
}
