namespace RealtimeDataSimulator.Maui.Services;

// MAUI(Mac Catalyst) 앱은 앱 번들 안에서 실행되기 때문에 WPF판처럼
// 출력 폴더 옆의 appsettings.Local.json을 그냥 열어보는 방식이 자연스럽지 않다.
// 대신 환경변수로 연결 문자열을 받는다 — 터미널에서 dotnet run 하기 전에
// export 한 줄만 실행하면 되고, 코드/저장소 어디에도 값이 남지 않는다.
public static class AppSettingsLoader
{
    private const string EnvVarName = "FASHIONAI_DB_CONNECTION";

    public static string GetConnectionString()
    {
        var cs = Environment.GetEnvironmentVariable(EnvVarName);
        if (string.IsNullOrWhiteSpace(cs))
        {
            throw new InvalidOperationException(
                $"환경변수 {EnvVarName}가 설정되어 있지 않습니다.\n" +
                "터미널에서 이 프로젝트를 실행하기 전에 아래처럼 설정하세요.\n" +
                "(backend 폴더에서 dotnet user-secrets list 로 확인한 ConnectionStrings:FashionAiDb 값을 그대로 넣으면 됩니다)\n\n" +
                $"export {EnvVarName}=\"Server=tcp:...;Initial Catalog=nqnqdb;...\"");
        }
        return cs;
    }
}
