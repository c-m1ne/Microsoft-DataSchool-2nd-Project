namespace FashionAiDashboard.Api.Models.Chat;

public class ChatMessageDto
{
    public int Id { get; set; }
    public string SenderId { get; set; } = "";
    public string SenderName { get; set; } = "";
    public string RecipientKey { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime SentAt { get; set; }
}

public record SendChatMessageRequest(string Text);
