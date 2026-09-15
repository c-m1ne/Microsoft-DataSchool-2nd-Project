namespace FashionAiDashboard.Client.Models;

public class KpiCardItem
{
    public string Title { get; set; } = "";
    public string ValueText { get; set; } = "";
    public string? SubText { get; set; }
    public bool IsPositiveTrend { get; set; }
}

public class SalesTrendPoint
{
    public DateTime Date { get; set; }
    public int Revenue { get; set; }
}

public class CategoryInventoryItem
{
    public string CategoryCode { get; set; } = "";
    public int Quantity { get; set; }
}