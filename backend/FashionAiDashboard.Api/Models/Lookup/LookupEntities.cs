using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace FashionAiDashboard.Api.Models.Lookup;

// 데이터조회 탭 설계서(나경) 4.2절 칩 쿼리용 — 읽기 전용, 집계 용도라 Keyless로 매핑.
[Table("return_request")]
[Keyless]
public class ReturnRequestRow
{
    [Column("request_date")]
    public DateTime RequestDate { get; set; }

    [Column("sku_code")]
    public string SkuCode { get; set; } = "";

    [Column("reason_code")]
    public string ReasonCode { get; set; } = "";
}

[Table("channel")]
public class ChannelRecord
{
    [Key]
    [Column("channel_id")]
    public int ChannelId { get; set; }

    [Column("name")]
    public string Name { get; set; } = "";
}
