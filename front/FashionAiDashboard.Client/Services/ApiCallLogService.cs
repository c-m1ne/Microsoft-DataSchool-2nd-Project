using System.Collections.ObjectModel;

namespace FashionAiDashboard.Client.Services;

// 2026-09-26: 실시간 데이터 시뮬레이터 모듈의 "API 호출 로그" 패널과 같은 개념을
// 이 앱에도 넣어달라는 요청으로 추가. 화면(ForecastApiService/LookupApiService 등)이
// 백엔드를 호출할 때마다 여기에 기록하고, 각 화면 상단 "로그조회" 버튼이 그 화면 몫만
// 골라서 팝업으로 보여준다.
public class ApiLogEntry
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string Screen { get; set; } = "";       // 예: "예측대조", "데이터 조회"
    public string Method { get; set; } = "";        // GET/POST
    public string Url { get; set; } = "";
    public bool Success { get; set; }
    public string StatusText { get; set; } = "";     // "200 OK" 또는 에러 메시지
    public long DurationMs { get; set; }

    public string DisplayTime => Timestamp.ToString("HH:mm:ss.fff");
    public string DisplayLine => $"{Method} {Url}";
    public string DisplayStatus => Success ? $"성공 · {StatusText} · {DurationMs}ms" : $"실패 · {StatusText}";
}

public static class ApiCallLogService
{
    private const int MaxEntries = 300;
    private static readonly object _lock = new();

    public static ObservableCollection<ApiLogEntry> Entries { get; } = new();

    public static void Log(string screen, string method, string url, bool success, string statusText, long durationMs)
    {
        var entry = new ApiLogEntry
        {
            Screen = screen,
            Method = method,
            Url = url,
            Success = success,
            StatusText = statusText,
            DurationMs = durationMs
        };

        MainThread.BeginInvokeOnMainThread(() =>
        {
            lock (_lock)
            {
                Entries.Insert(0, entry);
                while (Entries.Count > MaxEntries)
                    Entries.RemoveAt(Entries.Count - 1);
            }
        });
    }

    // 실제 HttpClient 호출을 감싸서 시간 측정 + 로그 기록을 한 번에 처리하는 헬퍼.
    public static async Task<T?> TrackAsync<T>(string screen, string method, string url, Func<Task<T?>> call)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var result = await call();
            sw.Stop();
            Log(screen, method, url, true, "OK", sw.ElapsedMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            sw.Stop();
            Log(screen, method, url, false, ex.Message, sw.ElapsedMilliseconds);
            throw;
        }
    }
}
