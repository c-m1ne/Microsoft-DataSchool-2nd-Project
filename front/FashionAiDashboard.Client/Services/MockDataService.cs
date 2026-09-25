using FashionAiDashboard.Client.Models;

namespace FashionAiDashboard.Client.Services;

public static class MockDataService
{
    private static readonly Random _rnd = new(42);

    private static List<ReorderRecommendation>? _cachedReorders;
    private static List<ForecastPoint>? _cachedForecastPoints;
    private static List<SkuErrorItem>? _cachedSkuErrorItems;
    private static List<KpiCardItem>? _cachedKpiCards;
    private static List<SalesTrendPoint>? _cachedSalesTrend;
    private static List<CategoryInventoryItem>? _cachedCategoryInventory;
    private static List<StaffMember>? _cachedStaffMembers;
    private static List<BoardPost>? _cachedBoardPosts;
    private static List<ChatThread>? _cachedChatThreads;

    public static List<ReorderRecommendation> GetReorderRecommendations()
    {
        if (_cachedReorders is not null) return _cachedReorders;

        var categories = new[] { "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" };
        var tiers = new[] { "HERO", "STEADY", "NICHE" };
        var colors = new[] { "BLK", "WHT", "PNK", "BGE", "NVY" };
        var sizes = new[] { "S", "M", "L", "XL" };
        var statuses = new[] { RecommendationStatus.Pending, RecommendationStatus.Approved, RecommendationStatus.Rejected };

        var list = new List<ReorderRecommendation>();
        for (int i = 1; i <= 40; i++)
        {
            var status = statuses[_rnd.Next(statuses.Length)];
            var createdAt = DateTime.Now.AddHours(-_rnd.Next(1, 240));

            var stockUrgency = Math.Round(_rnd.NextDouble(), 2);
            var popularityWeight = Math.Round(_rnd.NextDouble(), 2);
            var riskScore = Math.Round(stockUrgency * popularityWeight, 2);

            var reorderPoint = _rnd.Next(50, 150);
            var safetyStock = (int)(reorderPoint * 0.6);
            var availableQty = _rnd.Next(0, 200);
            var reservedQty = _rnd.Next(0, 50);

            var recentSales = Enumerable.Range(0, 14).Select(_ => _rnd.Next(0, 40)).ToList();

            list.Add(new ReorderRecommendation
            {
                Id = i,
                SkuCode = $"SKU-{1000 + i}",
                StyleName = $"샘플 스타일 {i}",
                CategoryCode = categories[_rnd.Next(categories.Length)],
                ColorCode = colors[_rnd.Next(colors.Length)],
                Size = sizes[_rnd.Next(sizes.Length)],
                PopularityTier = tiers[_rnd.Next(tiers.Length)],
                RiskScore = riskScore,
                StockUrgency = stockUrgency,
                PopularityWeight = popularityWeight,
                PredictedDemand = _rnd.Next(20, 500),
                RecommendedQty = _rnd.Next(10, 300),
                Status = status,
                CreatedAt = createdAt,
                DecidedAt = status == RecommendationStatus.Pending ? null : createdAt.AddHours(_rnd.Next(1, 48)),
                AvailableQty = availableQty,
                ReservedQty = reservedQty,
                SafetyStock = safetyStock,
                ReorderPoint = reorderPoint,
                RecentSales = recentSales
            });
        }

        _cachedReorders = list;
        return list;
    }

    public static List<ForecastPoint> GetForecastPoints()
    {
        if (_cachedForecastPoints is not null) return _cachedForecastPoints;

        var categories = new[] { "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" };
        var start = new DateTime(2026, 8, 20);
        const int days = 30;
        var rnd2 = new Random(7);
        var list = new List<ForecastPoint>();

        foreach (var cat in categories)
        {
            var baseDemand = rnd2.Next(80, 200);
            var noiseFactor = rnd2.NextDouble() * 0.25 + 0.05;

            for (int d = 0; d < days; d++)
            {
                var date = start.AddDays(d);
                var seasonalWave = Math.Sin(d / 5.0) * baseDemand * 0.15;
                var actual = Math.Max(10, (int)(baseDemand + seasonalWave + rnd2.Next(-15, 15)));
                var sign = rnd2.NextDouble() < 0.5 ? -1 : 1;
                var predicted = Math.Max(5, (int)(actual + sign * actual * noiseFactor * rnd2.NextDouble()));

                list.Add(new ForecastPoint { Date = date, CategoryCode = cat, Actual = actual, Predicted = predicted });
            }
        }

        _cachedForecastPoints = list;
        return list;
    }

    public static List<SkuErrorItem> GetSkuErrorItems()
    {
        if (_cachedSkuErrorItems is not null) return _cachedSkuErrorItems;

        var rnd3 = new Random(11);
        var list = new List<SkuErrorItem>();
        // 카테고리 필터(예측대조 탭) 클릭 시 SKU 표가 실제로 반응하도록 카테고리를 순환 배정.
        var skuCategories = new[] { "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" };

        for (int i = 1; i <= 15; i++)
        {
            var actual = rnd3.Next(20, 300);
            var errorRate = Math.Round(rnd3.NextDouble() * 40 + 2, 1);
            var sign = rnd3.NextDouble() < 0.5 ? -1 : 1;
            var predicted = Math.Max(1, (int)(actual + sign * actual * errorRate / 100.0));

            list.Add(new SkuErrorItem
            {
                SkuCode = $"SKU-{2000 + i}",
                StyleName = $"예측샘플 {i}",
                CategoryCode = skuCategories[(i - 1) % skuCategories.Length],
                Actual = actual,
                Predicted = predicted,
                ErrorRatePercent = errorRate
            });
        }

        _cachedSkuErrorItems = list.OrderByDescending(x => x.ErrorRatePercent).ToList();
        return _cachedSkuErrorItems;
    }

    public static List<LookupResultRow> RunLookupQuery(string questionId)
    {
        var rnd4 = new Random(questionId.GetHashCode());

        return questionId switch
        {
            "returns_by_category" => new[] { "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" }
                .Select(c => new LookupResultRow { Label = c, Value = $"{rnd4.Next(5, 60)}건" })
                .OrderByDescending(r => int.Parse(r.Value.Replace("건", "")))
                .ToList(),

            "top5_risk_sku" => GetReorderRecommendations()
                .OrderByDescending(r => r.RiskScore)
                .Take(5)
                .Select(r => new LookupResultRow { Label = r.SkuCode, Value = $"risk {r.RiskScore:F2}" })
                .ToList(),

            // 2026-09-25: 데이터조회 탭 설계서(나경) 지적사항 반영 — 실제 channel 컬럼 값(ZIGZAG/OFFLINE/WHOLESALE)으로 교체.
            // (기존에는 자사몰/무신사/카카오톡스토어 등 실제로 존재하지 않는 채널명이 들어가 있었음)
            "revenue_by_channel" => new[] { "ZIGZAG", "OFFLINE", "WHOLESALE" }
                .Select(ch => new LookupResultRow { Label = ch, Value = $"₩{rnd4.Next(5_000_000, 80_000_000):N0}" })
                .ToList(),

            "avg_sales_by_tier" => new[] { "HERO", "STEADY", "NICHE" }
                .Select(t => new LookupResultRow { Label = t, Value = $"{rnd4.Next(20, 300)}개" })
                .ToList(),

            _ => new List<LookupResultRow>()
        };
    }

    // 2026-09-25: 데이터조회 탭 설계서(나경) "정책 질문·채팅" 패널용 임시 응답.
    // 설계서 원칙("숫자는 쿼리가, 문장은 LLM이") 그대로, 실제 연동 전까지는 키워드 매칭으로 흉내만 낸다.
    // 추후 LookupController(/api/lookup/ask)가 완성되면 이 메서드 대신 실제 Foundry LLM 호출로 교체하면 된다.
    // 마크업 규칙: **강조**, §§링크 스타일§§ (실제 렌더링은 FormattedTextHelper가 담당)
    public static string GetPolicyAnswer(string question)
    {
        var q = question.Replace(" ", "");

        if (q.Contains("체형") || q.Contains("스펙") || (q.Contains("반려") && q.Contains("기준")))
            return "사이즈·패턴이 체형 데이터와 맞지 않을 때 사용하는 반려 사유입니다. 반려 시 담당자는 **Technical Designer**로 자동 라우팅되고, 협업 허브에 \"패턴 재검토 요청\" 알림 카드가 생성됩니다.\n\n§§원문 보기 — 28-collab-hub-spec §2-5§§";

        if (q.Contains("반품"))
            return "반품 정책: 상품 수령 후 7일 이내 신청 시 무료 반품이 가능합니다. **단순 변심은 왕복 배송비가 차감**됩니다. (임시 답변 — 실제 정책 문서 연동 예정)";

        if (q.Contains("발주") || q.Contains("재발주"))
            return "발주 승인 기준: **risk_score가 임계치를 초과한 SKU**는 팀장 승인 후 자동으로 Teams 카드가 발송되고, 승인/반려 결과가 Dataverse에 기록됩니다. (임시 답변 — 실제 정책 문서 연동 예정)";

        if (q.Contains("재고") || q.Contains("임계"))
            return "재고 임계치: 안전재고(safety_stock)는 **재발주점의 약 60% 수준**으로 설정되어 있으며, 카테고리별로 상이합니다. (임시 답변 — 실제 정책 문서 연동 예정)";

        if (q.Contains("승인") && (q.Contains("어디") || q.Contains("처리") || q.Contains("누가")))
            return "발주 추천의 승인/반려 자체는 **Teams 카드 + Power Automate**에서 처리되고, 그 결과가 Dataverse에 바로 반영됩니다. 이 앱(승인이력 탭)은 그 결과를 **조회만** 하는 화면이라 승인/반려 버튼이 없습니다. (임시 답변 — 실제 정책 문서 연동 예정)";

        if (q.Contains("위험도") || q.Contains("riskscore") || q.Contains("risk_score"))
            return "위험도(risk_score)는 발주 추천 우선순위를 매기는 지표로, 값이 임계치를 넘으면 팀장 승인이 필요한 건으로 분류됩니다. 승인이력 탭에서 위험도 높은순 정렬로 확인할 수 있습니다. (임시 답변 — 실제 정책 문서 연동 예정)";

        if (q.Contains("R05") || (q.Contains("쇼룸") && q.Contains("반품")))
            return "반품 사유 코드 **R05는 쇼룸 체험(매장 체험 후 반품)** 을 뜻합니다. 정상 판매 후 발생한 반품과 성격이 달라서, 반품 통계(데이터 조회 탭 '반품 많은 카테고리는?')에서 **별도로 집계**하고 본 통계에서는 제외합니다. (임시 답변 — 실제 정책 문서 연동 예정)";

        if (q.Contains("협업허브") || (q.Contains("발주") && q.Contains("반려") && (q.Contains("알림") || q.Contains("게시"))))
            return "발주가 반려되면 **협업 허브에 알림 카드가 자동으로 게시**되어 담당자가 바로 확인할 수 있습니다. (임시 답변 — 실제 정책 문서 연동 예정)";

        return $"'{question}'에 대한 정책 문서를 아직 찾지 못했습니다. 실제 연동 후에는 사내 정책 문서 요약을 바탕으로 답변합니다. (임시 답변)";
    }

    public static List<KpiCardItem> GetKpiCards()
    {
        if (_cachedKpiCards is not null) return _cachedKpiCards;

        _cachedKpiCards = new List<KpiCardItem>
        {
            new() { Title = "이번 달 매출", ValueText = "₩1.24억", SubText = "전월 대비 +8.2%", IsPositiveTrend = true },
            new() { Title = "재고 회전율", ValueText = "4.6회", SubText = "목표 5.0회", IsPositiveTrend = false },
            new() { Title = "반품율", ValueText = "12.3%", SubText = "임계치 18% 이내", IsPositiveTrend = true },
            new() { Title = "평균 주문금액", ValueText = "₩58,200", SubText = "전월 대비 +2.1%", IsPositiveTrend = true },
            new() { Title = "재구매율", ValueText = "30%", SubText = "표본 기준 추정치", IsPositiveTrend = true },
        };
        return _cachedKpiCards;
    }

    public static List<SalesTrendPoint> GetSalesTrend()
    {
        if (_cachedSalesTrend is not null) return _cachedSalesTrend;

        var rnd5 = new Random(21);
        var list = new List<SalesTrendPoint>();
        var start = DateTime.Today.AddDays(-13);
        var baseRevenue = 3_000_000;

        for (int i = 0; i < 14; i++)
        {
            var wave = Math.Sin(i / 3.0) * baseRevenue * 0.2;
            var revenue = Math.Max(500_000, (int)(baseRevenue + wave + rnd5.Next(-300_000, 300_000)));
            list.Add(new SalesTrendPoint { Date = start.AddDays(i), Revenue = revenue });
        }

        _cachedSalesTrend = list;
        return list;
    }

    public static List<CategoryInventoryItem> GetCategoryInventory()
    {
        if (_cachedCategoryInventory is not null) return _cachedCategoryInventory;

        var rnd6 = new Random(33);
        _cachedCategoryInventory = new[] { "TOP", "PNT", "OUT", "DRS", "CLR", "ACC" }
            .Select(c => new CategoryInventoryItem { CategoryCode = c, Quantity = rnd6.Next(200, 1500) })
            .ToList();
        return _cachedCategoryInventory;
    }

    // ===== 협업 허브: 팀 명단 (NQNQ Brand Cell + 데이터·AI팀 + Y2/Y3 + 유관부서 + 외부파트너) =====
    // 2026-09-26: 사용자 지시 — 실명은 전부 빼고 직급/역할명만 쓴다(향후 로그인 아이디 추가 대비).
    // Key는 코드 내부 조회용 식별자일 뿐 화면에는 절대 노출되지 않는다 — 화면에는 Title(직급)과
    // Dept(부서/소속)만 보인다.
    public static List<StaffMember> GetStaffMembers()
    {
        if (_cachedStaffMembers is not null) return _cachedStaffMembers;

        var colors = new[] { "#111827", "#F33283", "#4B5563", "#FF80B4", "#1F2937", "#9CA3AF" };

        var raw = new (string Key, string Title, string Dept, string Email)[]
        {
            ("brand-lead", "NQNQ Brand Lead", "경영진", ""),
            ("md-main", "NQNQ 메인 MD", "MD", ""),
            ("tech-designer", "Technical Designer", "디자이너", ""),
            ("content-marketer", "Content Marketer", "마케터", ""),
            ("visual-designer", "Visual Designer", "디자이너", ""),
            ("data-infra-lead", "Data & Infra Lead", "데이터·AI", ""),
            ("ai-forecast-lead", "AI Forecast Lead", "데이터·AI", ""),
            ("md-outer", "MD 2 (OUTER)", "MD", ""),
            ("showroom-hongdae", "쇼룸 매니저 (홍대 1호점)", "매장", ""),
            ("cs-lead", "CS 전담 연동 담당", "CS", ""),
            ("md-acc-drs", "MD 3 (ACC·DRS)", "MD", ""),
            ("md-wholesale", "MD 4 (홀세일 연계)", "MD", ""),
            ("showroom-gangnam", "쇼룸 매니저 (강남 2호점)", "매장", ""),
            ("wholesale-sales", "홀세일 영업 담당", "영업", ""),
            ("data-ai-ops", "데이터/AI 운영 담당", "데이터·AI", ""),
            ("mgmt-planning", "경영기획팀장", "유관부서(재무)", ""),
            ("accounting", "회계팀 파트장", "유관부서(재무)", ""),
            ("dev-lead", "광고커머스개발팀 수석", "유관부서(개발)", ""),
            ("scm-lead", "직진배송 풀필먼트팀장", "유관부서(SCM)", ""),
            ("partner-ceo", "성진어패럴 사장", "외부파트너", ""),
        };

        // 화면에 보이는 이름 자리(StaffMember.Name)에는 실명 대신 직급을 그대로 쓰고,
        // Title에는 부서/소속을 넣어 두 번째 줄에 보이게 한다(기존 레이아웃 그대로 재사용).
        _cachedStaffMembers = raw.Select((p, i) => new StaffMember
        {
            Id = p.Key,
            Name = p.Title,
            Title = p.Dept,
            Department = p.Dept,
            Initial = p.Title.Substring(0, 1),
            AvatarColorHex = colors[i % colors.Length],
            EmailPlaceholder = p.Email,
            // 실제 프레즌스 연동 전까지는 고정 패턴으로 온라인/자리비움 표시
            IsOnline = i % 4 != 0
        }).ToList();

        return _cachedStaffMembers;
    }

    public static List<BoardPost> GetBoardPosts()
    {
        if (_cachedBoardPosts is not null) return _cachedBoardPosts;

        var staff = GetStaffMembers();
        StaffMember Find(string key) => staff.FirstOrDefault(s => s.Id == key) ?? staff[0];

        _cachedBoardPosts = new List<BoardPost>
        {
            new() { Id = "seed1", Author = Find("brand-lead"), TimeText = "오늘 오전 9:10", Title = "", Content = "이번 주 금요일까지 프로모션 기획안 리뷰 부탁드립니다. 예산 승인 건도 같이 확인할게요." },
            new() { Id = "seed2", Author = Find("data-infra-lead"), TimeText = "어제 오후 6:45", Title = "", Content = "Dataverse 파이프라인 야간 배치 정상 완료했습니다. 오늘 아침 재고 스냅샷 반영됐어요." },
            new() { Id = "seed3", Author = Find("ai-forecast-lead"), TimeText = "어제 오후 3:20", Title = "", Content = "이번 주 예측 모델 held-out 검증 결과 MAPE 개선됐습니다. 예측대조 화면에서 확인 가능합니다." },
            new() { Id = "seed4", Author = Find("scm-lead"), TimeText = "2일 전", Title = "", Content = "신상품 5,000벌 입고 예정일 공유드립니다. 재고 부족 SKU는 별도로 알림 드릴게요." },
            new() { Id = "seed5", Author = Find("tech-designer"), TimeText = "3일 전", Title = "", Content = "샘플 2차 수정본 오늘 중으로 업로드 예정입니다. 체형 패턴 QC 완료되는 대로 공유드릴게요." },
        };

        return _cachedBoardPosts;
    }

    public static List<ChatThread> GetChatThreads()
    {
        if (_cachedChatThreads is not null) return _cachedChatThreads;

        var staff = GetStaffMembers();
        var threads = new List<ChatThread>();

        foreach (var s in staff)
        {
            var messages = new List<ChatMessage>();

            if (s.Id == "data-infra-lead")
            {
                // 문서 예시 대화 그대로 재현 (MD ↔ Data & Infra Lead)
                messages.Add(new ChatMessage { IsFromMe = false, Text = "30-data/31-nqnq-frame/50-org-workflow/53-virtual-team-profiles", TimeText = "어제 오후 11:58" });
                messages.Add(new ChatMessage { IsFromMe = false, Text = "경로 여기용", TimeText = "어제 오후 11:58" });
                messages.Add(new ChatMessage { IsFromMe = true, Text = "저", TimeText = "오전 12:01" });
                messages.Add(new ChatMessage { IsFromMe = true, Text = "프로젝트 칸반보드 팀즈에 만들었는데", TimeText = "오전 12:01" });
                messages.Add(new ChatMessage { IsFromMe = true, Text = "완료한거 체크해보실래요?", TimeText = "오전 12:01" });
            }
            else
            {
                messages.Add(new ChatMessage { IsFromMe = false, Text = "아직 대화 내역이 없습니다.", TimeText = "" });
            }

            threads.Add(new ChatThread { Staff = s, Messages = messages });
        }

        _cachedChatThreads = threads;
        return threads;
    }

    // ===== 이전 협업 허브 탭(태스크함/알림함)용 — 현재 화면에서는 미사용, 추후 재도입 대비 보존 =====
    public static List<TaskListItem> GetTaskListItems()
    {
        var staff = GetStaffMembers();
        StaffMember Find(string key) => staff.FirstOrDefault(s => s.Id == key) ?? staff[0];

        return new List<TaskListItem>
        {
            new() { TaskType = "재고이관", Requester = Find("scm-lead"), Reviewer = Find("md-main"), SlaText = "SLA 2일", StatusText = "검토" },
            new() { TaskType = "샘플수정요청", Requester = Find("tech-designer"), Reviewer = Find("md-main"), SlaText = "SLA 3일", StatusText = "요청" },
        };
    }

    public static List<AlertListItem> GetAlertListItems()
    {
        return new List<AlertListItem>
        {
            new() { TriggerType = "재고리오더", Priority = "긴급", Message = "안전재고 이하로 떨어진 SKU가 3건 발견되었습니다.", IsImplemented = true },
        };
    }
}