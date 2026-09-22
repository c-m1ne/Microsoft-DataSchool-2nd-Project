using FashionAiDashboard.Api.Data;
using FashionAiDashboard.Api.Models.Chat;
using Microsoft.EntityFrameworkCore;

namespace FashionAiDashboard.Api.Services;

public class ChatService : IChatService
{
    private readonly FashionAiDbContext _db;

    public ChatService(FashionAiDbContext db)
    {
        _db = db;
    }

    // 두 참여자의 키를 정렬해서 합치면 누가 보냈든(나->상대 / 상대->나) 같은 스레드로 묶인다.
    private static string BuildThreadKey(string a, string b)
    {
        var parts = new[] { a, b };
        Array.Sort(parts, StringComparer.Ordinal);
        return $"{parts[0]}__{parts[1]}";
    }

    public async Task<List<ChatMessageDto>> GetThreadAsync(string myId, string recipientKey)
    {
        var threadKey = BuildThreadKey(myId, recipientKey);

        var records = await _db.ChatMessages
            .AsNoTracking()
            .Where(m => m.ThreadKey == threadKey)
            .OrderBy(m => m.SentAt)
            .ToListAsync();

        return records.Select(ToDto).ToList();
    }

    public async Task<ChatMessageDto> SendAsync(string myId, string myName, string recipientKey, string text)
    {
        var record = new ChatMessageRecord
        {
            ThreadKey = BuildThreadKey(myId, recipientKey),
            SenderId = myId,
            SenderName = myName,
            RecipientKey = recipientKey,
            Text = text,
            SentAt = DateTime.UtcNow
        };

        _db.ChatMessages.Add(record);
        await _db.SaveChangesAsync();

        return ToDto(record);
    }

    private static ChatMessageDto ToDto(ChatMessageRecord r) => new()
    {
        Id = r.Id,
        SenderId = r.SenderId,
        SenderName = r.SenderName,
        RecipientKey = r.RecipientKey,
        Text = r.Text,
        SentAt = r.SentAt
    };
}
