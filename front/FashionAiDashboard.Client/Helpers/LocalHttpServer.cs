using System.Net;

namespace FashionAiDashboard.Client.Helpers;

// WebView가 로드하는 Power BI 임베드용 HTML을 file:// 로컬 파일이 아니라, 앱 안에 띄운
// 작은 로컬 HTTP 서버(127.0.0.1)로 서빙한다. WKWebView 입장에서는 평범한 http:// 페이지를
// 여는 것과 동일해지므로 로컬 파일 로드 특유의 샌드박스/권한 이슈를 피할 수 있다.
// 127.0.0.1(루프백) 접속은 App Transport Security 예외 대상이라 별도 설정 없이 항상 허용된다.
public static class LocalHttpServer
{
    private static HttpListener? _listener;
    private static int _port;
    private static readonly object Lock = new();

    public static int Port => _port;

    public static void EnsureStarted()
    {
        lock (Lock)
        {
            if (_listener is not null) return;

            for (int port = 51823; port < 51823 + 50; port++)
            {
                try
                {
                    var listener = new HttpListener();
                    listener.Prefixes.Add($"http://127.0.0.1:{port}/");
                    listener.Start();
                    _listener = listener;
                    _port = port;
                    break;
                }
                catch
                {
                    // 포트 사용 중이면 다음 포트로 재시도
                }
            }

            if (_listener is null) return;

            _ = Task.Run(AcceptLoopAsync);
        }
    }

    private static async Task AcceptLoopAsync()
    {
        var listener = _listener;
        if (listener is null) return;

        while (listener.IsListening)
        {
            HttpListenerContext ctx;
            try
            {
                ctx = await listener.GetContextAsync();
            }
            catch
            {
                break;
            }

            _ = Task.Run(() => Handle(ctx));
        }
    }

    private static void Handle(HttpListenerContext ctx)
    {
        try
        {
            var path = ctx.Request.Url?.AbsolutePath.TrimStart('/') ?? "";
            var fullPath = Path.Combine(FileSystem.CacheDirectory, path);

            if (!string.IsNullOrEmpty(path) && File.Exists(fullPath))
            {
                var bytes = File.ReadAllBytes(fullPath);
                ctx.Response.ContentType = "text/html; charset=utf-8";
                ctx.Response.ContentLength64 = bytes.Length;
                ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            }
            else
            {
                ctx.Response.StatusCode = 404;
            }
        }
        catch
        {
            try { ctx.Response.StatusCode = 500; } catch { /* ignore */ }
        }
        finally
        {
            try { ctx.Response.OutputStream.Close(); } catch { /* ignore */ }
            try { ctx.Response.Close(); } catch { /* ignore */ }
        }
    }
}
