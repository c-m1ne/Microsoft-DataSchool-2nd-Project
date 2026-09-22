using System.Net.Http.Headers;
using System.Net.Http.Json;
using Azure.Core;
using Azure.Identity;
using FashionAiDashboard.Api.Models;
using Microsoft.Extensions.Options;

namespace FashionAiDashboard.Api.Services;

// Dataverse Web API(OData v4)로 ReorderRecommendation 테이블을 조회하는 서비스.
// 인증은 Power BI 연동(PowerBiEmbedService)과 동일하게 서비스 주체(client credentials) 방식을 쓴다.
// 앱 등록: Solar-Dataverse-031 (Elixirr 테넌트) / Application User + "ReorderRecommendation Reader" 보안 역할 부여 완료.
//
// 필드 스키마는 2026-09-17 make.powerapps.com 테이블/열 화면에서 직접 확인 완료.
// status 옵션셋 값은 ReorderStatus enum 참고 (Pending=941380000 / Approved=941380001 / Rejected=941380002).
public class DataverseService : IDataverseService
{
    private readonly DataverseOptions _options;
    private readonly HttpClient _httpClient;
    private readonly ILogger<DataverseService> _logger;

    // Dataverse 테이블 논리이름(cr65a_reorderrecommendation)의 EntitySet(복수형) 이름.
    private const string ReorderRecommendationEntitySet = "cr65a_reorderrecommendations";

    // CollabHubPost 테이블(cr65a_collabhubpost)의 EntitySet(복수형) 이름.
    private const string CollabHubPostEntitySet = "cr65a_collabhubposts";

    public DataverseService(IOptions<DataverseOptions> options, IHttpClientFactory httpClientFactory, ILogger<DataverseService> logger)
    {
        _options = options.Value;
        _httpClient = httpClientFactory.CreateClient(nameof(DataverseService));
        _logger = logger;
    }

    public async Task<IReadOnlyList<ReorderRecommendationDto>> GetReorderRecommendationsAsync()
    {
        // PowerBiEmbedService와 동일한 컨벤션: 설정이 비어 있으면 500이 아니라
        // "아직 준비 안 됨(503)"으로 구분해서 응답할 수 있도록 InvalidOperationException을 던진다.
        if (string.IsNullOrWhiteSpace(_options.EnvironmentUrl))
        {
            throw new InvalidOperationException("Dataverse:EnvironmentUrl이 설정되지 않았다. appsettings.json 또는 사용자 시크릿을 확인해야 한다.");
        }

        if (string.IsNullOrWhiteSpace(_options.ClientSecret))
        {
            throw new InvalidOperationException("Dataverse:ClientSecret이 설정되지 않았다. dotnet user-secrets 또는 Key Vault 설정을 확인해야 한다.");
        }

        var token = await GetAccessTokenAsync();

        // 필요한 필드만 $select로 골라 받는다 — 시스템 필드(@odata.etag, _owninguser_value 등)까지
        // 전부 내려받을 필요가 없고, DTO에 없는 필드는 어차피 역직렬화 시 무시된다.
        var selectFields = string.Join(",",
            "cr65a_reorderrecommendationid",
            "cr65a_sku_code",
            "cr65a_predicted_demand",
            "cr65a_recommended_qty",
            "cr65a_risk_score",
            "cr65a_status",
            "cr65a_created_at",
            "cr65a_resolved_at",
            "cr65a_approved_by",
            "cr65a_rejection_reason",
            "cr65a_auto_decided",
            "cr65a_auto_decidable");

        var requestUrl = $"{_options.EnvironmentUrl.TrimEnd('/')}/api/data/v9.2/{ReorderRecommendationEntitySet}?$select={selectFields}";

        using var request = new HttpRequestMessage(HttpMethod.Get, requestUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        // Dataverse Web API 필수 헤더 (OData v4 규격 명시).
        request.Headers.Add("OData-MaxVersion", "4.0");
        request.Headers.Add("OData-Version", "4.0");

        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<ODataResponse>();
        return payload?.Value ?? new List<ReorderRecommendationDto>();
    }

    public async Task<IReadOnlyList<CollabHubPostDto>> GetCollabHubPostsAsync()
    {
        if (string.IsNullOrWhiteSpace(_options.EnvironmentUrl))
        {
            throw new InvalidOperationException("Dataverse:EnvironmentUrl이 설정되지 않았다. appsettings.json 또는 사용자 시크릿을 확인해야 한다.");
        }

        if (string.IsNullOrWhiteSpace(_options.ClientSecret))
        {
            throw new InvalidOperationException("Dataverse:ClientSecret이 설정되지 않았다. dotnet user-secrets 또는 Key Vault 설정을 확인해야 한다.");
        }

        var token = await GetAccessTokenAsync();

        var selectFields = string.Join(",",
            "cr65a_collabhubpostid",
            "cr65a_message",
            "cr65a_posttype",
            "cr65a_relatedskucode",
            "cr65a_relatedrecordid",
            "cr65a_approvedby",
            "createdon");

        // 최신 게시글이 먼저 오도록 정렬 — 협업허브 게시판은 최근 알림이 위에 보여야 한다.
        var requestUrl = $"{_options.EnvironmentUrl.TrimEnd('/')}/api/data/v9.2/{CollabHubPostEntitySet}?$select={selectFields}&$orderby=createdon desc";

        using var request = new HttpRequestMessage(HttpMethod.Get, requestUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Add("OData-MaxVersion", "4.0");
        request.Headers.Add("OData-Version", "4.0");

        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<CollabHubPostODataResponse>();
        return payload?.Value ?? new List<CollabHubPostDto>();
    }

    private async Task<string> GetAccessTokenAsync()
    {
        // Power BI 쪽과 동일하게 ClientSecretCredential을 사용한 daemon(client credentials) 플로우.
        // scope는 Dataverse 환경 URL 자체 + "/.default" (사용자 위임 없이 앱 권한으로 토큰 발급).
        var credential = new ClientSecretCredential(_options.TenantId, _options.ClientId, _options.ClientSecret);
        var scope = $"{_options.EnvironmentUrl!.TrimEnd('/')}/.default";
        var tokenRequestContext = new TokenRequestContext(new[] { scope });
        var accessToken = await credential.GetTokenAsync(tokenRequestContext);
        return accessToken.Token;
    }

    // Dataverse Web API의 컬렉션 응답 포맷("value" 배열 안에 레코드들이 들어있음) 매핑용.
    private class ODataResponse
    {
        public List<ReorderRecommendationDto> Value { get; set; } = new();
    }

    private class CollabHubPostODataResponse
    {
        public List<CollabHubPostDto> Value { get; set; } = new();
    }
}
