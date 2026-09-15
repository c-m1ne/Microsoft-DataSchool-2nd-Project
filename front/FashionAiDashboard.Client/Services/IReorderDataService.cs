using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

public interface IReorderDataService
{
    Task<List<ReorderRecommendation>> GetReorderRecommendationsAsync();
}