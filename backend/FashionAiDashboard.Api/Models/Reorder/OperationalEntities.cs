using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionAiDashboard.Api.Models.Reorder;

// 기존 운영 데이터(Azure SQL, dbo 스키마) 조회 전용 엔티티.
// 백엔드 기획서 4.1절에 문서화된 "주요 컬럼"만 매핑했다 — 실제 스키마에
// 이보다 컬럼이 더 있을 수 있으니, dotnet ef 마이그레이션/조회 시
// 컬럼명이 안 맞는 오류가 나면 실제 테이블 스키마를 확인해서 맞춰야 한다.
// 이 엔티티들은 쓰기 없이 읽기 전용(발주추천 계산용)으로만 쓴다.

[Table("product")]
public class ProductRecord
{
    [Key]
    [Column("product_id")]
    public string ProductId { get; set; } = "";

    [Column("category_code")]
    public string CategoryCode { get; set; } = "";

    // 데이터조회 탭 설계서(나경) 4.2절 칩 쿼리에서 필요 — 실제 컬럼명이 다르면
    // (예: style_name이 sku 테이블에 있다든지) 확인 후 맞춰야 한다.
    [Column("popularity_tier")]
    public string? PopularityTier { get; set; }

    [Column("line_type")]
    public string? LineType { get; set; }

    [Column("style_name")]
    public string? StyleName { get; set; }
}

[Table("sku")]
public class SkuRecord
{
    [Key]
    [Column("sku_code")]
    public string SkuCode { get; set; } = "";

    [Column("product_id")]
    public string ProductId { get; set; } = "";

    [Column("color_code")]
    public string ColorCode { get; set; } = "";

    [Column("size")]
    public string Size { get; set; } = "";
}

[Table("inventory")]
public class InventoryRecord
{
    // inventory는 sku_code가 PK 역할을 한다고 가정 (기획서 4.1절 기준).
    [Key]
    [Column("sku_code")]
    public string SkuCode { get; set; } = "";

    [Column("available_qty")]
    public int AvailableQty { get; set; }

    [Column("reserved_qty")]
    public int ReservedQty { get; set; }

    [Column("safety_stock")]
    public int SafetyStock { get; set; }

    [Column("reorder_point")]
    public int ReorderPoint { get; set; }
}

[Table("orders")]
public class OrderRecord
{
    [Key]
    [Column("order_id")]
    public int OrderId { get; set; }

    [Column("order_date")]
    public DateTime OrderDate { get; set; }

    // 데이터조회 탭 설계서(나경) 4.2절 revenue_by_channel 칩 쿼리에서 필요.
    [Column("channel_id")]
    public int? ChannelId { get; set; }

    [Column("total_amount")]
    public decimal? TotalAmount { get; set; }
}

[Table("order_item")]
public class OrderItemRecord
{
    [Key]
    [Column("order_item_id")]
    public int OrderItemId { get; set; }

    [Column("order_id")]
    public int OrderId { get; set; }

    [Column("sku_code")]
    public string SkuCode { get; set; } = "";

    [Column("qty")]
    public int Qty { get; set; }
}
