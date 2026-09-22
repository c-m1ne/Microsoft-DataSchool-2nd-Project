using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionAiDashboard.Api.Models.Chat;

// app.chat_message — 협업허브 채팅의 실제 메시지 저장소.
// 상대방(recipient_key)은 아직 실제 로그인 계정이 아니라 프론트의 목업 직원 목록(StaffMember.Id)을
// 그대로 키로 쓴다 — 실제 사용자 로스터가 생기기 전까지는 "내가 보낸 메시지가 실제로 남는다"는
// 의미만 우선 확보하고, 상대방이 그 메시지를 실제로 받는 것은 로스터 기능이 붙은 뒤의 일이다.
[Table("chat_message", Schema = "app")]
public class ChatMessageRecord
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    // 스레드 식별자: 로그인한 사용자(oid)와 상대방 키를 정렬해 합친 값.
    // 예: "5dt041-oid__staff-3" — 누가 보냈든 같은 스레드로 묶이도록 한다.
    [Column("thread_key")]
    public string ThreadKey { get; set; } = "";

    [Column("sender_id")]
    public string SenderId { get; set; } = "";

    [Column("sender_name")]
    public string SenderName { get; set; } = "";

    [Column("recipient_key")]
    public string RecipientKey { get; set; } = "";

    [Column("text")]
    public string Text { get; set; } = "";

    [Column("sent_at")]
    public DateTime SentAt { get; set; }
}
