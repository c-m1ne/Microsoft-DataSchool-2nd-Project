namespace FashionAiDashboard.Client.Models;

public class CalendarEvent
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = "";
    public DateTime Date { get; set; }
    public string StaffName { get; set; } = "";
    public string StaffTitle { get; set; } = "";
    public string TaskType { get; set; } = "";
    public string HourText { get; set; } = "";
    public string Detail { get; set; } = "";
}

public class CalendarDayCell
{
    public int Day { get; set; }
    public DateTime Date { get; set; }
    public bool IsCurrentMonth { get; set; }
    public bool IsToday { get; set; }
    public bool HasEvents { get; set; }
    public List<string> EventSummaries { get; set; } = new();
    public string ExtraCountText { get; set; } = "";
    public bool HasExtra => !string.IsNullOrEmpty(ExtraCountText);
}