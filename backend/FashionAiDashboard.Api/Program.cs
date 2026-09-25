using Azure.Identity;
using FashionAiDashboard.Api.Data;
using FashionAiDashboard.Api.Models;
using FashionAiDashboard.Api.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// 배포 환경(Azure App Service)에서는 로컬 User Secrets 대신 Key Vault에서 시크릿을 읽어온다.
// App Service의 Configuration에 KeyVaultName만 설정하면(Managed Identity로 접근),
// ConnectionStrings--FashionAiDb / EntraId--ClientId / PowerBi--ClientSecret 등을
// Key Vault에 같은 이름(':' -> '--')으로 등록해두는 것만으로 자동 반영된다.
// 로컬 개발 환경에는 KeyVaultName이 없으므로 기존 User Secrets 방식 그대로 동작한다.
var keyVaultName = builder.Configuration["KeyVaultName"];
if (!string.IsNullOrEmpty(keyVaultName))
{
    var keyVaultUri = new Uri($"https://{keyVaultName}.vault.azure.net/");
    builder.Configuration.AddAzureKeyVault(keyVaultUri, new DefaultAzureCredential());
}

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Power BI Embedded (1순위 작업 — 백엔드 아키텍처 기획서 8장)
builder.Services.Configure<PowerBiOptions>(builder.Configuration.GetSection(PowerBiOptions.SectionName));
builder.Services.AddScoped<IPowerBiEmbedService, PowerBiEmbedService>();

// Dataverse (ReorderRecommendation 조회) — 서비스 주체(Solar-Dataverse-031, Elixirr 테넌트) 등록,
// Application User 등록 및 "ReorderRecommendation Reader" 보안 역할 부여까지 완료.
// DataverseService가 Dataverse Web API(OData)를 호출하므로 HttpClient 등록이 필요하다.
builder.Services.Configure<DataverseOptions>(builder.Configuration.GetSection(DataverseOptions.SectionName));
builder.Services.AddHttpClient();
builder.Services.AddScoped<IDataverseService, DataverseService>();

// 승인이력(발주추천) — 백엔드 기획서 6장, 2순위(전환 1번)
builder.Services.AddDbContext<FashionAiDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("FashionAiDb"),
        sql => sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null)));
builder.Services.AddScoped<IReorderService, ReorderService>();

// 예측대조 — 예측대조 탭 설계서(나경, 2026-09-25) 7절, 최민 담당 작업 4/5번.
builder.Services.AddScoped<IForecastService, ForecastService>();

// 데이터조회 — 데이터조회 탭 설계서(나경, 2026-09-25) 7절, 최민 담당 작업 2/3번.
builder.Services.AddScoped<ILookupService, LookupService>();

// 정책 질문(데이터조회 탭 우측 채팅) — Foundry 배포 모델(gpt-5.6-terra) 연동.
// 나경 결정(2026-09-24): AI Search 인덱스 없이 정책 문서 요약을 프롬프트에 직접 넣는 방식.
// PolicyChat:Endpoint / PolicyChat:ApiKey는 Key Vault 또는 App Service Configuration으로만 설정한다.
builder.Services.Configure<PolicyChatOptions>(builder.Configuration.GetSection(PolicyChatOptions.SectionName));
builder.Services.AddHttpClient(nameof(PolicyChatService));
builder.Services.AddScoped<IPolicyChatService, PolicyChatService>();

// 협업허브 채팅 — 실제 메시지 저장(백엔드 우선 구축).
builder.Services.AddScoped<IChatService, ChatService>();

// 로그인 시 실제로 역할까지 확인된 계정 명부 — 일정 추가 폼 등 "사람 선택" 드롭다운을
// 목업이 아니라 진짜 로그인한 계정들로 채우기 위한 용도.
builder.Services.AddScoped<IUserDirectoryService, UserDirectoryService>();

// 로그인(MSAL) — 백엔드 기획서 6장, 2순위. MAUI가 MSAL로 발급받은 토큰을
// Authorization: Bearer 헤더로 보내면 여기서 Entra ID 기준으로 검증한다.
// appsettings.json의 EntraId:ClientId는 Solar-Client 앱 등록 완료 후 채워 넣어야 한다.
builder.Services.AddAuthentication(Microsoft.Identity.Web.Constants.Bearer)
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("EntraId"));
builder.Services.AddAuthorization();

// App Service 상태 모니터링용 헬스체크 (/health) — 배포 후 Azure에서 인스턴스 정상 여부를 확인하는 데 쓴다.
builder.Services.AddHealthChecks();

// Application Insights — App Service Configuration에 APPLICATIONINSIGHTS_CONNECTION_STRING을
// 설정하면 자동으로 텔레메트리를 수집한다. 설정 안 되어 있으면 조용히 아무것도 안 하므로
// 로컬 개발 환경에는 영향 없음. 배포 후 수정이 잦을 예정이라 에러/성능 모니터링이 미리 있는 게 좋다.
builder.Services.AddApplicationInsightsTelemetry();

var app = builder.Build();

// Azure App Service는 리버스 프록시 뒤에서 동작하므로, 실제 요청이 HTTPS로 왔다는 걸
// X-Forwarded-Proto 헤더로 알려준다. 이걸 반영해줘야 UseHttpsRedirection/인증 흐름이
// App Service 환경에서도 로컬과 동일하게 정확히 동작한다.
var forwardedHeaderOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedHeaderOptions.KnownNetworks.Clear();
forwardedHeaderOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeaderOptions);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
