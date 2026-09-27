using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FashionAiDashboard.Api.Models;
using FashionAiDashboard.Api.Models.Lookup;
using Microsoft.Extensions.Options;

namespace FashionAiDashboard.Api.Services;

// 정책 질문(데이터조회 탭 우측 채팅) — Foundry 배포 모델(gpt-5.6-terra) 호출.
// 나경 결정(2026-09-24): AI Search 인덱스 없이, 정책 문서 5개 요약을 시스템 프롬프트에
// 직접 넣는 방식으로 처리한다. 인증/호출 방식은 PowerBi/Dataverse 서비스와 동일 컨벤션
// (IOptions + IHttpClientFactory), Azure OpenAI 호환 chat/completions 규격을 그대로 사용한다.
//
// 중요: 아래 시스템 프롬프트(BuildSystemPrompt)는 이전에 Mock으로 작성해뒀던 정책 답변 초안을
// "이름 전부 배제 → 직급/역할명만 사용" 규칙(2026-09-26 사용자 지시)에 맞춰 다시 정리한 것이다.
// 나경님이 준 최신 표의 정확한 수치(재주문점 공식, 반품율 경고 임계치 등)가 이 초안과 다르면
// 이 메서드만 그 값으로 갱신하면 된다 — 나머지 호출/DI 구조는 그대로 재사용 가능.
//
// 이름 → 직급/역할 매핑(향후 로그인 아이디 추가 대비, 실명은 코드/응답 어디에도 쓰지 않는다):
// MD / Technical Designer / 경영기획 / Brand Lead / SCM / 회계 / CS(팀 단위, 원래도 이름 아님).
public class PolicyChatService : IPolicyChatService
{
    private readonly PolicyChatOptions _options;
    private readonly HttpClient _httpClient;
    private readonly ILogger<PolicyChatService> _logger;

    public PolicyChatService(IOptions<PolicyChatOptions> options, IHttpClientFactory httpClientFactory, ILogger<PolicyChatService> logger)
    {
        _options = options.Value;
        _httpClient = httpClientFactory.CreateClient(nameof(PolicyChatService));
        _logger = logger;
    }

    public async Task<PolicyAskResponseDto> AskAsync(string question, List<PolicyChatTurnDto>? history)
    {
        if (string.IsNullOrWhiteSpace(_options.Endpoint))
        {
            throw new InvalidOperationException("PolicyChat:Endpoint가 설정되지 않았다. App Service Configuration 또는 Key Vault를 확인해야 한다.");
        }

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException("PolicyChat:ApiKey가 설정되지 않았다. App Service Configuration 또는 Key Vault를 확인해야 한다.");
        }

        var messages = new List<ChatMessage> { new("system", BuildSystemPrompt()) };

        // 이전 턴을 같이 보내서 "top10으로 바꿔줘" 같은 이어지는 질문도 맥락을 유지하게 한다.
        // 너무 길어지지 않도록 최근 8턴만 유지.
        if (history is { Count: > 0 })
        {
            foreach (var turn in history.TakeLast(8))
            {
                messages.Add(new ChatMessage(turn.IsUser ? "user" : "assistant", turn.Text));
            }
        }

        messages.Add(new ChatMessage("user", question));

        var requestBody = new ChatCompletionRequest
        {
            Messages = messages,
            MaxCompletionTokens = 700
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        // Azure OpenAI/Foundry 채팅 완료 엔드포인트 관례 — api-key 헤더로 인증한다.
        request.Headers.Add("api-key", _options.ApiKey);
        request.Content = JsonContent.Create(requestBody);

        using var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            _logger.LogError("Foundry 정책 챗봇 호출 실패: {Status} {Body}", response.StatusCode, body);
            throw new HttpRequestException($"Foundry 호출 실패: {response.StatusCode}");
        }

        var payload = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>();
        var answer = payload?.Choices?.FirstOrDefault()?.Message?.Content?.Trim();

        return new PolicyAskResponseDto
        {
            Answer = string.IsNullOrWhiteSpace(answer)
                ? "답변을 생성하지 못했어요 — 다시 시도해 주세요."
                : answer
        };
    }

    // 정책 문서 5개 요약(나경 결정, 2026-09-24) — 이름은 전부 배제하고 직급/역할명만 사용한다.
    private static string BuildSystemPrompt()
    {
        return """
        너는 FashionAiDashboard(패션 재고/판매 대시보드) 사내 정책 문서를 요약해 답하는 도우미다.
        아래 "정책 문서 요약" 안의 내용만 근거로 답하고, 요약에 없는 내용은 추측하지 말고
        "해당 내용은 정책 문서에서 확인되지 않는다"고 답해라.

        답변 규칙:
        - 사람 이름은 어디에도 절대 언급하지 말고, 반드시 직급/역할명만 사용한다.
          (MD, Technical Designer, 경영기획, Brand Lead, SCM, 회계, CS)
        - 되도록 3~5문장 이내로 간결하게 답한다.
        - 이전 대화 맥락(예: "top10으로 바꿔줘", "이번엔 지난달 기준으로")이 있으면
          그 맥락을 이어받아 자연스럽게 답한다.
        - 근거가 된 문서가 있으면 답변 끝에 "§§원문 보기 — 문서명§§" 형태로 한 줄 남긴다(없으면 생략).

        === 정책 문서 요약 (5개 영역) ===

        1. 발주/재주문 기준 (SCM · MD)
        재고 위험도(risk_score)가 임계치를 초과한 SKU는 발주 추천 우선순위 상위로 분류되고,
        SCM 담당자 검토 후 팀장 승인이 필요한 건으로 넘어간다. 안전재고(safety_stock)는
        재발주점(reorder point)의 약 60% 수준으로 설정되며 카테고리별로 다르다.

        2. 반품율 경고 임계치 (경영기획 · MD)
        반품율 KPI는 18% 이내를 정상 범위로 본다. 반품 사유 코드는 R01(사이즈 안 맞음, 재입고 가능),
        R02(색상/이미지 상이, 재입고 가능), R03(단순 변심, 30일 이내·착용 흔적 없을 시 재입고 가능),
        R04(불량/하자, 재입고 불가·수선 또는 폐기), R05(쇼룸 체험 후 온라인 재구매 사이즈 변경) 5개다.
        반품율 통계는 R01~R04만 집계하고 R05는 3번 항목대로 별도 처리한다.

        3. R05(쇼룸 체험 반품) 처리 (CS · SCM)
        R05는 매장 쇼룸 체험 후 온라인에서 사이즈를 바꿔 재구매하는 경우로, 정상 반품과 성격이
        달라 반품율 통계(예: "반품 많은 카테고리는?")에서 별도로 집계하고 본 통계에서는 제외한다.
        최우선 처리 대상으로 SLA 1일 이내 처리를 원칙으로 한다.

        4. 발주 승인 체인 (SCM · 경영기획)
        발주 추천의 승인/반려 자체는 Teams 카드 + Power Automate에서 처리되고, 그 결과가
        Dataverse에 바로 기록된다. 대시보드의 "승인 이력" 탭은 이 결과를 조회만 하는 화면이라
        승인/반려 버튼은 없다.

        5. 반려 태그 라우팅 (Technical Designer · Brand Lead)
        체형/스펙 데이터와 맞지 않아 반려된 건은 Technical Designer에게 자동으로 라우팅되고,
        협업 허브에 "패턴 재검토 요청" 알림 카드가 생성된다. 그 외 사유로 발주가 반려되면
        협업 허브에 알림 카드가 자동으로 게시되어 담당자(SCM/Brand Lead)가 바로 확인할 수 있다.
        """;
    }

    private record ChatMessage(string Role, string Content);

    private class ChatCompletionRequest
    {
        [JsonPropertyName("messages")]
        public List<ChatMessage> Messages { get; set; } = new();

        // gpt-5.6-terra는 GPT-5 계열 reasoning 모델이라 temperature(기본값 1 외의 값)를
        // 보내면 Foundry가 400을 반환한다(그게 이번 500 에러의 원인이었다) — 그래서 temperature는
        // 아예 안 보낸다. 토큰 제한도 reasoning 모델 규격에 맞춰 max_tokens 대신
        // max_completion_tokens를 사용한다.
        [JsonPropertyName("max_completion_tokens")]
        public int MaxCompletionTokens { get; set; } = 700;
    }

    private class ChatCompletionResponse
    {
        [JsonPropertyName("choices")]
        public List<ChatChoice>? Choices { get; set; }
    }

    private class ChatChoice
    {
        [JsonPropertyName("message")]
        public ChatChoiceMessage? Message { get; set; }
    }

    private class ChatChoiceMessage
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }
}
