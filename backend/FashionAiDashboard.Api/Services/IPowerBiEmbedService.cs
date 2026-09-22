using FashionAiDashboard.Api.Models;

namespace FashionAiDashboard.Api.Services;

public interface IPowerBiEmbedService
{
    Task<PowerBiEmbedInfo> GetHomeReportEmbedInfoAsync();
}
