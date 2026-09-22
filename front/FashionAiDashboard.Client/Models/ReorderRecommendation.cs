namespace FashionAiDashboard.Client.Models;

public enum RecommendationStatus
{
    Pending,
    Approved,
    Rejected
}

public class ReorderRecommendation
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
    public RecommendationStatus Status { get; set; }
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