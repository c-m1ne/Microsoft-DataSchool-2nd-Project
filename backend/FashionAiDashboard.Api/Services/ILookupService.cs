using FashionAiDashboard.Api.Models.Lookup;

namespace FashionAiDashboard.Api.Services;

public interface ILookupService
{
    List<LookupQuestionDto> GetQuestions();
    Task<LookupResponseDto> RunAsync(string questionId, string? period);
}
