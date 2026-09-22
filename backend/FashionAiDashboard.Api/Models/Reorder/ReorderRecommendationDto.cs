namespace FashionAiDashboard.Api.Models.Reorder;

// 프론트엔드 FashionAiDashboard.Client.Models.ReorderRecommendation과
// 필드명을 1:1로 맞춘 응답 DTO. MockReorderDataService를 ReorderApiService로
// 교체할 때 역직렬화 매핑을 그대로 재사용할 수 있게 하기 위함
// (프론트 기획서 4장, 화면 전환 우선순위 1위).
public class ReorderRecommendationDto
{
    public int Id { get; set; }
    public string SkuCode { get; set; } = "";
    public string StyleName { get; set; } = "";
    public string CategoryCode { get; set; } = "";
    public string ColorCode { get; set; } = "";
    public string Size { get; set; } = "";
    public string PopularityTier { get; set; } = "";
    public double RiskScore { get; set; }
    public int PredictedDemand { get; set; }
    public int RecommendedQty { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string RejectionReason { get; set; } = "";

    public double StockUrgency { get; set; }
    public double PopularityWeight { get; set; }

    public int AvailableQty { get; set; }
    public int ReservedQty { get; set; }
    public int SafetyStock { get; set; }
    public int ReorderPoint { get; set; }

    public List<int> RecentSales { get; set; } = new();
}
