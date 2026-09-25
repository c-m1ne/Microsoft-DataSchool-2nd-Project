using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

public interface ILookupDataService
{
    Task<List<LookupQuestion>> GetQuestionsAsync();
    Task<LookupRunResult> RunAsync(string questionId, string? period = null);
}

// 백엔드 LookupResponseDto를 앱이 쓰기 편한 모양으로 줄인 것.
// (자연어 질의는 아직 없어서 rows[].values[0]만 LookupResultRow.Value로 쓴다 — 설계서 7절 비고)
public class LookupRunResult
{
    public List<LookupResultRow> Rows { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public string? Summary { get; set; }
}
