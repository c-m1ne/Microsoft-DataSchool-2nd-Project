namespace FashionAiDashboard.Client.Models;

public class StaffMember
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public string Department { get; set; } = "";
    public string Initial { get; set; } = "";
    public string AvatarColorHex { get; set; } = "#111827";
    public string EmailPlaceholder { get; set; } = "";
}

public class ChatMessage
{
    public bool IsFromMe { get; set; }
    public string Text { get; set; } = "";
    public string TimeText { get; set; } = "";
}

public class ChatThread
{
    public StaffMember Staff { get; set; } = new();
    public List<ChatMessage> Messages { get; set; } = new();
}

public class BoardPost
{
    public StaffMember Author { get; set; } = new();
    public string TimeText { get; set; } = "";
    public string Content { get; set; } = "";
}

// ===== 이전 탭 구조(태스크함/알림함)에서 쓰던 모델 — 현재는 미사용, 추후 재도입 대비 보존 =====
public class TaskListItem
{
    public string TaskType { get; set; } = "";
    public StaffMember Requester { get; set; } = new();
    public StaffMember Reviewer { get; set; } = new();
    public string SlaText { get; set; } = "";
    public string StatusText { get; set; } = "요청";
}

public class AlertListItem
{
    public string TriggerType { get; set; } = "";
    public string Priority { get; set; } = "";
    public string Message { get; set; } = "";
    public bool IsImplemented { get; set; }
}