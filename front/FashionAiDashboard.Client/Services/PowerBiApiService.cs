using System.Net.Http.Headers;
using System.Net.Http.Json;
using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

// 홈 화면 WebView가 이 서비스를 통해 백엔드(PowerBiController → PowerBiEmbedService)에서
// 임베드 URL/토큰을 받아온다. appsettings.json의 PowerBi:WorkspaceId/ReportId가
// 041 계정 전용 새 워크스페이스("Solar-Home-041")의 리포트를 가리키도록
// 이미 갱신되어 있으므로, 이 서비스는 그 값만 그대로 화면에 그려주면 된다.
public class PowerBiApiService
{
    // 실패 시 null을 조용히 반환하는 대신, 단계별로 구체적인 예외를 던진다 —
    // 홈 화면 상태 메시지(PowerBiStatusText)에 그대로 표시되어 원인을 바로 알 수 있다.
    public async Task<PowerBiEmbedInfo?> GetHomeEmbedInfoAsync()
    {
        string? token;
        try
        {
            token = await TokenProvider.GetAccessTokenAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"토큰 발급 단계에서 예외: {ex.GetType().Name} - {ex.Message}", ex);
        }

        if (string.IsNullOrEmpty(token))
            throw new InvalidOperationException("토큰이 비어있음 (TokenProvider가 null/빈 문자열 반환)");

        using var http = new HttpClient { BaseAddress = new Uri(AuthConfig.ApiBaseUrl), Timeout = TimeSpan.FromSeconds(20) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        HttpResponseMessage response;
        try
        {
            response = await http.GetAsync("/api/powerbi/embed-info");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"HTTP 요청 단계에서 예외 (BaseAddress={AuthConfig.ApiBaseUrl}): {ex.GetType().Name} - {ex.Message}", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"서버 응답 실패: {(int)response.StatusCode} {response.ReasonPhrase} / body: {body}");
        }

        PowerBiEmbedInfo? info;
        try
        {
            var rawBody = await response.Content.ReadAsStringAsync();
            info = System.Text.Json.JsonSerializer.Deserialize<PowerBiEmbedInfo>(rawBody, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"JSON 파싱 실패: {ex.GetType().Name} - {ex.Message}", ex);
        }

        if (info is null)
            throw new InvalidOperationException("파싱 결과가 null (서버 응답 본문이 예상 형식이 아님)");

        if (string.IsNullOrEmpty(info.EmbedToken) || string.IsNullOrEmpty(info.EmbedUrl) || string.IsNullOrEmpty(info.ReportId))
            throw new InvalidOperationException($"응답 필드 누락: tokenLen={info.EmbedToken?.Length ?? 0}, embedUrlLen={info.EmbedUrl?.Length ?? 0}, reportId='{info.ReportId}'");

        return info;
    }

    // powerbi-client(JS SDK, CDN)로 리포트 전체 페이지를 그리는 HTML (참고/폴백용으로 남겨둠).
    // 실제 홈 화면은 아래 BuildVisualEmbedHtml로 KPI/차트 한 자리씩 따로 그린다.
    public static string BuildEmbedHtml(PowerBiEmbedInfo info)
    {
        return $$"""
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="utf-8" />
            <!-- iOS(아이폰) WKWebView는 viewport 메타가 없으면 980px 데스크톱 폭으로 배치한 뒤 축소해서
                 Power BI 비주얼이 아주 작게 보인다. MacCatalyst WKWebView는 이 태그를 무시하므로 영향 없음. -->
            <meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no" />
            <script src="https://cdn.jsdelivr.net/npm/powerbi-client@2.23.1/dist/powerbi.min.js"></script>
            <style>
                html, body, #reportContainer { margin:0; padding:0; width:100%; height:100%; background:transparent; }
            </style>
        </head>
        <body>
            <div id="reportContainer"></div>
            <script>
                var models = window['powerbi-client'].models;
                var config = {
                    type: 'report',
                    tokenType: models.TokenType.Embed,
                    accessToken: "{{info.EmbedToken}}",
                    embedUrl: "{{info.EmbedUrl}}",
                    id: "{{info.ReportId}}",
                    permissions: models.Permissions.Read,
                    settings: {
                        panes: { filters: { visible: false }, pageNavigation: { visible: false } },
                        background: models.BackgroundType.Transparent
                    }
                };
                var container = document.getElementById('reportContainer');
                window.powerbi.embed(container, config);
            </script>
        </body>
        </html>
        """;
    }

    // Report/definition/pages/f35865e4b008223ecce8 아래 각 visual.json의 "name" 값(v3.pbix 직접 확인, 2026-09-22 갱신).
    // 페이지가 하나뿐이라 pageName은 전부 동일하고 visualName만 다르다.
    // KPI 카드(SalesCard/ReturnRateCard/AvgOrderCard/InventoryTurnCard)는 추세 축·대상 필드가
    // 추가되면서 시각적 개체 자체가 재생성돼 GUID가 이전(v2)과 전부 다르다 — 예전 GUID로
    // 두면 embed가 "visualNotFound"로 조용히 실패하니 반드시 이 값들로 맞춰야 한다.
    // 재구매율(RepeatPurchaseCard)은 v3 리디자인에서 제외되어 더 이상 존재하지 않는다.
    public static class HomeReportVisuals
    {
        public const string PageName = "f35865e4b008223ecce8";
        public const string SalesCard = "fec08dd098d159805c55";           // 이번 달 매출 (KPI)
        public const string ReturnRateCard = "d7a3e26a876c364aa1ad";      // 반품율 (KPI)
        public const string AvgOrderCard = "26bd28c5d98702097acb";        // 평균 주문금액 (KPI)
        public const string InventoryTurnCard = "ff432ab6bc63799ad908";   // 재고 회전율 (KPI)
        public const string SalesTrendChart = "73b167413c95481b4312";     // 최근 14일 매출 추이 (lineChart)
        public const string CategoryInventoryChart = "872e103b6db2ecb4a9b3"; // 카테고리별 재고 현황 (columnChart)
        public const string SalesPieChart = "dc96b6fd5c9059088ace";       // 매출액 (pieChart)
        public const string ReturnReasonChart = "4087d16ad4d298847508";   // 반품 현황 (clusteredBarChart)
        public const string StoreMapChart = "cc8f03efa9c007969702";       // 매장 별 매출 (map)
        public const string ActivityHeatmap = "047cfbc9da976cbd50dd";     // 활동 히트맵 (요일 x 시간대, pivotTable)
    }

    // KPI 카드/차트를 각자 자리에 하나씩 그리기 위한 개별 비주얼 임베드.
    // 리포트 전체가 아니라 pageName+visualName으로 지정한 시각적 개체 하나만 렌더링한다.
    // isCard: 지금은 레이아웃 분기에 안 쓰지만(2026-09-29, 아래 참고) 호출부 시그니처 호환을
    //         위해 남겨둠. 카드/차트 모두 customLayout.pageSize를 WebView 컨테이너의 실제
    //         픽셀 크기(clientWidth/clientHeight)로 지정해서 FitToPage로 맞춘다 — 그래야
    //         리포트 "페이지" 원래 종횡비 기준으로 레터박싱(빈 여백)이 남는 문제 없이
    //         컨테이너를 꽉 채운다.
    // filterTable/filterColumn: 캘린더로 고른 조회 기간이 걸릴 기준 테이블/컬럼
    //         (매출·주문 계열은 orders/order_date, 반품 사유 분포는 return_request/request_date).
    // rangeStart/rangeEnd: 로드 직후('loaded' 이벤트) 자동으로 걸어 줄 초기 날짜 범위.
    //         이후 사용자가 캘린더에서 "적용"을 누르면 HomePage.xaml.cs가 EvaluateJavaScriptAsync로
    //         같은 window.applyDateFilter를 다시 호출한다 (재임베드 없이 setFilters만 다시 호출).
    // 폰에서 Power BI 비주얼을 축소해 보여주는 배율 (BuildVisualEmbedHtml의 viewportScale 설명 참고).
    private const string PhoneVisualScale = "0.7";

    // 비주얼별 폰 배율 예외 — 매장 지도는 범례(매장 이름)가 길어서 0.7로도 "청량리 오프라인..."처럼
    // 잘려서 더 넓은 캔버스(더 작은 배율)를 준다.
    private static readonly Dictionary<string, string> PhoneVisualScaleOverrides = new()
    {
        [HomeReportVisuals.StoreMapChart] = "0.55",
    };

    public static string BuildVisualEmbedHtml(
        PowerBiEmbedInfo info,
        string visualName,
        bool isCard,
        string filterTable = "orders",
        string filterColumn = "order_date",
        DateTime? rangeStart = null,
        DateTime? rangeEnd = null)
    {
        var initialStartIso = (rangeStart ?? DateTime.Today.AddDays(-13)).ToString("yyyy-MM-dd");
        var initialEndIso = (rangeEnd ?? DateTime.Today).ToString("yyyy-MM-dd");

        // 폰: 비주얼을 화면보다 넓게(1/scale 배) 배치한 뒤 scale 배로 축소해서 보여준다.
        // 폰 폭(약 350pt)에 1:1로 그리면 Power BI가 범례/표 셀에 줄 공간이 모자라 "강동 오..."처럼
        // 글자가 잘린다. 보기 전용 임베드(Read 권한)라 범례 위치 같은 서식은 런타임에 못 바꾸므로
        // 캔버스를 키우는 방식으로 대응한다. MacCatalyst WKWebView는 viewport 메타를 무시하므로 영향 없음.
        var viewportScale = DeviceInfo.Idiom != DeviceIdiom.Phone ? "1"
            : PhoneVisualScaleOverrides.TryGetValue(visualName, out var overrideScale) ? overrideScale : PhoneVisualScale;

        // 카드/차트 모두 리포트에 적용해 둔 다크 테마(ReportThemeDark)의 배경/색을 그대로 사용한다.
        return $$"""
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="utf-8" />
            <!-- iOS(아이폰) WKWebView는 viewport 메타가 없으면 980px 데스크톱 폭으로 배치한 뒤 축소해서
                 Power BI 비주얼이 아주 작게 보인다. MacCatalyst WKWebView는 이 태그를 무시하므로 영향 없음. -->
            <meta name="viewport" content="width=device-width, initial-scale={{viewportScale}}, maximum-scale={{viewportScale}}, user-scalable=no" />
            <script src="https://cdn.jsdelivr.net/npm/powerbi-client@2.23.1/dist/powerbi.min.js"></script>
            <style>
                html, body { margin:0; padding:0; width:100%; height:100%; background:#1B1B20; overflow:hidden; position:relative; }
                #vc { position:absolute; inset:0; border-radius:20px; overflow:hidden; background:#1B1B20; }
                /* Power BI가 비주얼 주위에 그리는 기본 사각 테두리/그림자를 제거해서 카드 안에
                   자연스럽게 묻히도록 함 (뼈대가 그대로 드러나 보이던 문제, 2026-09-27). */
                #vc iframe { border: none !important; outline: none !important; box-shadow: none !important; background: transparent !important; }
                #err { position:absolute; top:0; left:0; right:0; z-index:10; background:rgba(27,27,32,0.92); }
            </style>
        </head>
        <body>
            <div id="vc"></div>
            <div id="err" style="display:block; color:#9a9aa5; font:12px monospace; padding:10px; white-space:pre-wrap;">스크립트 실행됨 - 임베드 시도 중...</div>
            <script>
                var __settled = false;
                function showError(msg, color) {
                    __settled = true;
                    var e = document.getElementById('err');
                    e.style.display = 'block';
                    e.style.color = color || '#ff8a8a';
                    e.textContent = String(msg);
                }
                // 필터가 실제로 걸렸는지 눈으로 바로 확인할 수 있도록, 성공 시 잠깐 초록색으로
                // 표시했다가 1.5초 뒤 사라진다 (디버깅용 — 문제 없다고 확인되면 나중에 지워도 됨).
                function flashOk(msg) {
                    var e = document.getElementById('err');
                    e.style.display = 'block';
                    e.style.color = '#7CFFB2';
                    e.textContent = String(msg);
                    setTimeout(function () {
                        if (e.textContent === msg) e.style.display = 'none';
                    }, 1500);
                }
                window.onerror = function (msg, src, line, col, err) {
                    showError('JS 오류: ' + msg + ' (' + line + ':' + col + ')');
                };
                setTimeout(function () {
                    if (!__settled) {
                        showError('시간 초과: 8초 안에 로드/에러 이벤트가 없음 (네트워크 접근 문제 가능성)');
                    }
                }, 8000);
                try {
                    if (!window['powerbi-client']) {
                        showError('powerbi-client SDK 로드 실패 (CDN 접근 불가?)');
                    } else {
                        var models = window['powerbi-client'].models;
                        var container = document.getElementById('vc');
                        // 2026-09-29: FitToWidth/FitToPage만 쓰면 리포트 "페이지" 전체의 원래 종횡비를
                        // 기준으로 스케일링돼서, 컨테이너가 그 비율과 다르면 위아래(or 좌우)에 빈 여백이
                        // 남는다 — 지금까지는 HeightRequest 숫자를 눈대중으로 줄여서 대응했었는데,
                        // 컨테이너가 실제로 받은 픽셀 크기를 그대로 "가상 페이지 크기(pageSize)"로 넘겨주면
                        // Power BI가 그 크기에 맞춰 다시 계산하기 때문에 레터박싱 없이 꽉 채울 수 있다.
                        // (컨테이너 크기가 0일 만큼 레이아웃이 안 끝난 극히 드문 경우를 대비해 최소값 폴백)
                        var vcWidth = Math.max(container.clientWidth || 0, 100);
                        var vcHeight = Math.max(container.clientHeight || 0, 100);
                        var config = {
                            type: 'visual',
                            tokenType: models.TokenType.Embed,
                            accessToken: "{{info.EmbedToken}}",
                            embedUrl: "{{info.EmbedUrl}}",
                            id: "{{info.ReportId}}",
                            pageName: "{{HomeReportVisuals.PageName}}",
                            visualName: "{{visualName}}",
                            permissions: models.Permissions.Read,
                            settings: {
                                // Default(리포트 테마 배경) 대신 Transparent로 바꿔서 비주얼 자체 배경/테두리
                                // 박스가 그려지지 않게 하고, 카드 배경(#1B1B20)이 그대로 비치게 한다
                                // — "PowerBI 사각 테두리가 그대로 노출된다"는 문제의 원인이었다 (2026-09-27).
                                background: models.BackgroundType.Transparent,
                                layoutType: models.LayoutType.Custom,
                                customLayout: {
                                    displayOption: models.DisplayOption.FitToPage,
                                    pageSize: {
                                        type: models.PageSizeType.Custom,
                                        width: vcWidth,
                                        height: vcHeight
                                    }
                                },
                                visualSettings: {
                                    visualHeaders: [
                                        { settings: { visible: false } }
                                    ]
                                }
                            }
                        };
                        var embedded = window.powerbi.embed(container, config);
                        var visualRendered = false;
                        embedded.on('rendered', function () { visualRendered = true; });

                        // 조회 기간 캘린더 필터 브릿지 — HomePage.xaml.cs가 "적용"을 누를 때마다
                        // WebView.EvaluateJavaScriptAsync로 이 함수를 다시 호출한다.
                        // table/column을 생략하면 이 비주얼이 원래 쓰던 기준(filterTable/filterColumn)을 그대로 쓴다.
                        window.applyDateFilter = function (startIso, endIso, tableName, columnName) {
                            var filter = {
                                $schema: "http://powerbi.com/product/schema#advanced",
                                target: {
                                    table: tableName || "{{filterTable}}",
                                    column: columnName || "{{filterColumn}}"
                                },
                                logicalOperator: "And",
                                conditions: [
                                    { operator: "GreaterThanOrEqual", value: startIso },
                                    { operator: "LessThanOrEqual", value: endIso }
                                ]
                            };
                            if (!embedded || !embedded.setFilters) {
                                showError('이 비주얼은 setFilters를 지원하지 않음 (SDK 버전/임베드 타입 확인 필요)');
                                return;
                            }
                            // 매트릭스처럼 내부 렌더링 단계가 여러 번인 비주얼은 'loaded' 이벤트가 뜬
                            // 직후에도 필터 수신 준비가 아직 안 끝나 'visualNotFound'를 던질 때가 있다
                            // (2026-09-28, 활동 히트맵에서 실제로 재현됨). 1차 수정(재시도 4회, 최대 3.6초)은
                            // 실기기에서 매번 실패해 여유가 부족했던 것으로 보여, 2차 수정(2026-09-29)에서
                            // 'rendered' 이벤트까지 기다렸다가 첫 시도를 하고 재시도 폭도 늘림.
                            // 그래도 실패하면 detailedMessage/errorCode까지 화면에 표시해 실제 원인을 알 수 있게 함.
                            var maxAttempts = 6;
                            var delays = [500, 1000, 2000, 3000, 4000];
                            function describe(e) {
                                if (!e) return 'unknown';
                                var parts = [];
                                if (e.message) parts.push(e.message);
                                if (e.detailedMessage) parts.push(e.detailedMessage);
                                if (e.errorCode) parts.push('code=' + e.errorCode);
                                return parts.length ? parts.join(' / ') : JSON.stringify(e);
                            }
                            function attempt(n) {
                                embedded.setFilters([filter]).then(function () {
                                    flashOk('필터 적용됨: ' + startIso + ' ~ ' + endIso);
                                }).catch(function (e) {
                                    var msg = describe(e);
                                    if (n < maxAttempts && /visualNotFound|notFound/i.test(msg)) {
                                        setTimeout(function () { attempt(n + 1); }, delays[n - 1] || 4000);
                                    } else {
                                        showError('필터 적용 오류(' + n + '회 시도): ' + msg);
                                    }
                                });
                            }
                            if (visualRendered) {
                                attempt(1);
                            } else {
                                var waited = 0;
                                var waitTimer = setInterval(function () {
                                    waited += 200;
                                    if (visualRendered || waited >= 2000) {
                                        clearInterval(waitTimer);
                                        attempt(1);
                                    }
                                }, 200);
                            }
                        };

                        embedded.on('error', function (event) {
                            showError('임베드 오류: ' + JSON.stringify(event.detail));
                        });
                        embedded.on('loaded', function () {
                            __settled = true;
                            document.getElementById('err').style.display = 'none';
                            // 로드 직후 현재 선택된 기간을 자동으로 걸어준다.
                            window.applyDateFilter("{{initialStartIso}}", "{{initialEndIso}}");
                        });
                    }
                } catch (ex) {
                    showError('embed() 예외: ' + ex.message);
                }
            </script>
        </body>
        </html>
        """;
    }
}
