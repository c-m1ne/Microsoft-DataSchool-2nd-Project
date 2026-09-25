using FashionAiDashboard.Api.Models.Lookup;

namespace FashionAiDashboard.Api.Services;

public interface IPolicyChatService
{
    Task<PolicyAskResponseDto> AskAsync(string question, List<PolicyChatTurnDto>? history);
}
