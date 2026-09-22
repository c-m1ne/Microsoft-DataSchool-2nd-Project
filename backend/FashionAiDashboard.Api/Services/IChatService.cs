using FashionAiDashboard.Api.Models.Chat;

namespace FashionAiDashboard.Api.Services;

public interface IChatService
{
    Task<List<ChatMessageDto>> GetThreadAsync(string myId, string recipientKey);
    Task<ChatMessageDto> SendAsync(string myId, string myName, string recipientKey, string text);
}
