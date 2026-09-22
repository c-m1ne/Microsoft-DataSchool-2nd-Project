using System.Text.Json;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

// 협업 허브(게시판 글쓰기, 채팅 송수신)의 로컬 영구 저장소.
// CalendarService와 동일하게 기기 로컬 JSON 파일에 저장하는 임시 방식이며,
// 추후 실제 백엔드 API 연동 시 이 클래스의 내부 구현만 교체하면 되도록 설계함.
public static class CollabHubService
{
    private static readonly string BoardFilePath = Path.Combine(FileSystem.AppDataDirectory, "collab_board_posts.json");
    private static readonly string ChatFilePath = Path.Combine(FileSystem.AppDataDirectory, "collab_chat_messages.json");

    private static List<BoardPost>? _boardCache;
    private static Dictionary<string, List<ChatMessage>>? _chatCache;

    // ---------- 게시판 ----------

    public static async Task<List<BoardPost>> LoadBoardPostsAsync()
    {
        if (_boardCache is not null) return _boardCache;

        try
        {
            if (File.Exists(BoardFilePath))
            {
                var json = await File.ReadAllTextAsync(BoardFilePath);
                _boardCache = JsonSerializer.Deserialize<List<BoardPost>>(json) ?? new List<BoardPost>();
            }
            else
            {
                // 최초 실행: 시드 게시물로 초기화한 뒤 그대로 저장 — 이후부터는
                // 이 저장소가 유일한 출처가 되어 삭제/추가가 항상 정상 반영됨
                _boardCache = MockDataService.GetBoardPosts().ToList();
                await SaveBoardAsync(_boardCache);
            }
        }
        catch
        {
            _boardCache = new List<BoardPost>();
        }

        return _boardCache;
    }

    public static async Task AddBoardPostAsync(BoardPost post)
    {
        var list = await LoadBoardPostsAsync();
        list.Insert(0, post);
        await SaveBoardAsync(list);
    }

    public static async Task DeleteBoardPostAsync(string id)
    {
        var list = await LoadBoardPostsAsync();
        list.RemoveAll(p => p.Id == id);
        await SaveBoardAsync(list);
    }

    private static async Task SaveBoardAsync(List<BoardPost> list)
    {
        try
        {
            var json = JsonSerializer.Serialize(list);
            await File.WriteAllTextAsync(BoardFilePath, json);
        }
        catch
        {
        }
    }

    // ---------- 채팅 ----------

    public static async Task<Dictionary<string, List<ChatMessage>>> LoadChatMessagesAsync()
    {
        if (_chatCache is not null) return _chatCache;

        try
        {
            if (File.Exists(ChatFilePath))
            {
                var json = await File.ReadAllTextAsync(ChatFilePath);
                _chatCache = JsonSerializer.Deserialize<Dictionary<string, List<ChatMessage>>>(json) ?? new Dictionary<string, List<ChatMessage>>();
            }
            else
            {
                _chatCache = new Dictionary<string, List<ChatMessage>>();
            }
        }
        catch
        {
            _chatCache = new Dictionary<string, List<ChatMessage>>();
        }

        return _chatCache;
    }

    public static async Task<List<ChatMessage>> GetSavedMessagesAsync(string staffId)
    {
        var dict = await LoadChatMessagesAsync();
        return dict.TryGetValue(staffId, out var list) ? list : new List<ChatMessage>();
    }

    public static async Task AddChatMessageAsync(string staffId, ChatMessage message)
    {
        var dict = await LoadChatMessagesAsync();
        if (!dict.TryGetValue(staffId, out var list))
        {
            list = new List<ChatMessage>();
            dict[staffId] = list;
        }

        list.Add(message);
        await SaveChatAsync(dict);
    }

    private static async Task SaveChatAsync(Dictionary<string, List<ChatMessage>> dict)
    {
        try
        {
            var json = JsonSerializer.Serialize(dict);
            await File.WriteAllTextAsync(ChatFilePath, json);
        }
        catch
        {
        }
    }
}
