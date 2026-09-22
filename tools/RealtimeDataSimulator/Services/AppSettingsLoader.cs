using Microsoft.Extensions.Configuration;

namespace RealtimeDataSimulator.Services;

public static class AppSettingsLoader
{
    public static string GetConnectionString()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.Sample.json", optional: true)
            .AddJsonFile("appsettings.Local.json", optional: true)
            .Build();

        var cs = config.GetConnectionString("FashionAiDb");

        if (string.IsNullOrWhiteSpace(cs) || cs.Contains("__FILL_ME_IN__"))
        {
            throw new InvalidOperationException(
                "appsettings.Local.json에 실제 Azure SQL 연결 문자열이 없습니다.\n" +
                "1) appsettings.Sample.json을 복사해서 appsettings.Local.json으로 만드세요.\n" +
                "2) backend 폴더에서 dotnet user-secrets list 로 ConnectionStrings:FashionAiDb 값을 확인해서 그대로 넣으세요.");
        }

        return cs;
    }
}
