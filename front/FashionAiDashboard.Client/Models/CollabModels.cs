namespace FashionAiDashboard.Client.Models;

// 백엔드 AuthController(/api/auth/users)가 내려주는, 실제로 로그인해서 역할이 확인된 계정.
// 일정 추가 폼의 "작성자" 선택지처럼 목업이 아니라 진짜 사람이 필요한 곳에서 쓴다.
public class RegisteredUser
{
    public string ObjectId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "";
}

public class StaffMember
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public string Department { get; set; } = "";
    public string Initial { get; set; } = "";
    public string AvatarColorHex { get; set; } = "#111827";
    public string EmailPlaceholder { get; set; } = "";

    // 온라인 상태 표시용 (실제 프레즌스 연동 전까지는 고정값으로 표시)
    public bool IsOnline { get; set; } = true;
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
    public string Id { get; set; } = "";
    public StaffMember Author { get; set; } = new();
    public string TimeText { get; set; } = "";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";

    // 작성 시 서식 툴바(굵게/기울임/밑줄/취소선) 적용 결과를 그대로 보존해 목록에도 동일하게 반영
    public FontAttributes FontAttributes { get; set; } = FontAttributes.None;
    public TextDecorations TextDecorations { get; set; } = TextDecorations.None;

    public bool HasTitle => !string.IsNullOrWhiteSpace(Title);

    // Dataverse CollabHubPost(재발주 승인/반려 알림)에서 온 게시글이면 true.
    // 이 게시판의 원본 데이터가 아니라 Power Automate가 남긴 로그를 읽어와 보여주는 것뿐이라
    // 여기서 삭제할 수 없다(CollabHubService 로컬 저장소에 존재하지 않는 항목이라 지워도 효과 없음).
    public bool IsSystemPost { get; set; }
    public bool CanDelete => !IsSystemPost;
}

// Dataverse CollabHubPost 테이블 레코드를 프론트에서 쓰기 좋게 정리한 모델.
// 백엔드 CollabHubPostDto와 필드명을 맞춘 응답(camelCase) 기준.
public class CollabHubPostRecord
{
    public Guid Id { get; set; }
    public string? Message { get; set; }

    // 백엔드가 [JsonConverter(typeof(JsonStringEnumConverter))]로 내려주므로 "Approved"/"Rejected" 문자열.
    public string PostType { get; set; } = "Approved";
    public string? RelatedSkuCode { get; set; }
    public string? RelatedRecordId { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? CreatedAt { get; set; }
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
