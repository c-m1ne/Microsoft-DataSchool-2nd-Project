using System.Text.Json;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

public static class CalendarService
{
    private static readonly string FilePath = Path.Combine(FileSystem.AppDataDirectory, "calendar_events.json");
    private static List<CalendarEvent>? _cache;

    public static async Task<List<CalendarEvent>> LoadEventsAsync()
    {
        if (_cache is not null) return _cache;

        try
        {
            if (File.Exists(FilePath))
            {
                var json = await File.ReadAllTextAsync(FilePath);
                _cache = JsonSerializer.Deserialize<List<CalendarEvent>>(json) ?? new List<CalendarEvent>();
            }
            else
            {
                _cache = new List<CalendarEvent>();
            }
        }
        catch
        {
            _cache = new List<CalendarEvent>();
        }

        return _cache;
    }

    public static async Task AddEventAsync(CalendarEvent evt)
    {
        var list = await LoadEventsAsync();
        list.Add(evt);
        await SaveAsync(list);
    }

    public static async Task DeleteEventAsync(string id)
    {
        var list = await LoadEventsAsync();
        list.RemoveAll(e => e.Id == id);
        await SaveAsync(list);
    }

    private static async Task SaveAsync(List<CalendarEvent> list)
    {
        try
        {
            var json = JsonSerializer.Serialize(list);
            await File.WriteAllTextAsync(FilePath, json);
        }
        catch
        {
        }
    }
}