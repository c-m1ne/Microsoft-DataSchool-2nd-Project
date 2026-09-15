namespace FashionAiDashboard.Client.Models;

public class ForecastPoint
{
    public DateTime Date { get; set; }
    public string CategoryCode { get; set; } = "";
    public int Actual { get; set; }
    public int Predicted { get; set; }
}

public class SkuErrorItem
{
    public string SkuCode { get; set; } = "";
    public string StyleName { get; set; } = "";
    public int Actual { get; set; }
    public int Predicted { get; set; }
    public double ErrorRatePercent { get; set; }
}

public class CategoryErrorBar
{
    public string CategoryCode { get; set; } = "";
    public double ErrorRatePercent { get; set; }
    public double? ThresholdPercent { get; set; }
}