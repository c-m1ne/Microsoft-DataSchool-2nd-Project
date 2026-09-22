using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionAiDashboard.Api.Models.Auth;

// app.registered_user — 실제로 로그인해서(Entra) 유효한 앱 역할까지 배정된 계정만 모아두는 명부.
// AuthController.GetMe()가 역할 확인에 성공할 때마다 이 테이블을 upsert한다 — 그래서
// "역할/권한이 등록된 사람"만 프론트의 사람 선택 드롭다운(예: 일정 추가 폼의 작성자)에 자동으로 나타나고,
// 새 계정이 로그인하면 별도 작업 없이 바로 그 목록에 반영된다.
[Table("registered_user", Schema = "app")]
public class RegisteredUserRecord
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("object_id")]
    public string ObjectId { get; set; } = "";

    [Column("display_name")]
    public string DisplayName { get; set; } = "";

    [Column("email")]
    public string Email { get; set; } = "";

    [Column("role")]
    public string Role { get; set; } = "";

    [Column("first_seen_at")]
    public DateTime FirstSeenAt { get; set; }

    [Column("last_seen_at")]
    public DateTime LastSeenAt { get; set; }
}
