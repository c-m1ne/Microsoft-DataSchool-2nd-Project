using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

public class MockReorderDataService : IReorderDataService
{
    public Task<List<ReorderRecommendation>> GetReorderRecommendationsAsync()
        => Task.FromResult(MockDataService.GetReorderRecommendations());
}