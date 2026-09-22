using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

public class MockReorderDataService : IReorderDataService
{
    public Task<List<ReorderRecommendation>> GetReorderRecommendationsAsync()
        => Task.FromResult(MockDataService.GetReorderRecommendations());

    public Task<ReorderRecommendation?> ApproveAsync(int id)
    {
        var item = MockDataService.GetReorderRecommendations().FirstOrDefault(r => r.Id == id);
        if (item is null) return Task.FromResult<ReorderRecommendation?>(null);

        item.Status = RecommendationStatus.Approved;
        item.DecidedAt = DateTime.Now;
        return Task.FromResult<ReorderRecommendation?>(item);
    }

    public Task<ReorderRecommendation?> RejectAsync(int id, string reason)
    {
        var item = MockDataService.GetReorderRecommendations().FirstOrDefault(r => r.Id == id);
        if (item is null) return Task.FromResult<ReorderRecommendation?>(null);

        item.Status = RecommendationStatus.Rejected;
        item.DecidedAt = DateTime.Now;
        item.RejectionReason = reason;
        return Task.FromResult<ReorderRecommendation?>(item);
    }
}
