using FashionAiDashboard.Api.Data;
using FashionAiDashboard.Api.Models;
using FashionAiDashboard.Api.Models.Lookup;
using Microsoft.EntityFrameworkCore;

namespace FashionAiDashboard.Api.Services;

// 데이터조회 탭 설계서(나경, 2026-09-25) 4절 그대로 구현.
// 범위: 확정된 칩 4개(4.1절 "유지")만 우선 연동. 후보 2개(below_reorder_by_category ·
// top5_sellers_7d)는 나경님 칩 확정(9/25 목표) 전이라 이번 단계에서는 뺐다.
// 자연어 질의(/ask) · 정책 질문 · LLM 요약(5·6절)은 별도 작업(9/27 이후, 최민)으로 남겨둔다 —
// 설계서 완료 기준: "LLM이 꺼져 있어도 칩 조회는 동작해야 한다".
public class LookupService : ILookupService
{
    private static readonly List<LookupQuestionDto> Questions = new()
    {
        new() { Id = "returns_by_category", Title = "이번 주 반품 많은 카테고리는?" },
        new() { Id = "top5_risk_sku", Title = "가장 위험한 SKU 5개는?" },
        new() { Id = "revenue_by_channel", Title = "이번 달 채널별 매출은?" },
        new() { Id = "avg_sales_by_tier", Title = "인기도 티어별 평균 판매량은?" }
    };

    private readonly FashionAiDbContext _db;
    private readonly IDataverseService _dataverseService;
    private readonly ILogger<LookupService> _logger;

    public LookupService(FashionAiDbContext db, IDataverseService dataverseService, ILogger<LookupService> logger)
    {
        _db = db;
        _dataverseService = dataverseService;
        _logger = logger;
    }

    public List<LookupQuestionDto> GetQuestions() => Questions;

    public async Task<LookupResponseDto> RunAsync(string questionId, string? period)
    {
        var question = Questions.FirstOrDefault(q => q.Id == questionId);
        if (question is null)
        {
            return new LookupResponseDto { Type = "unsupported", QuestionId = questionId, Title = questionId };
        }

        return questionId switch
        {
            "returns_by_category" => await RunReturnsByCategoryAsync(period),
            "top5_risk_sku" => await RunTop5RiskSkuAsync(),
            "revenue_by_channel" => await RunRevenueByChannelAsync(period),
            "avg_sales_by_tier" => await RunAvgSalesByTierAsync(period),
            _ => new LookupResponseDto { Type = "unsupported", QuestionId = questionId, Title = question.Title }
        };
    }

    // "이번 주 · 이번 달"의 "지금" = MIN(현재 시각, 주문 데이터의 마지막 시각) — 설계서 4.3절.
    private async Task<DateTime> ResolveNowAsync()
    {
        var lastOrderDate = await _db.Orders.OrderByDescending(o => o.OrderDate).Select(o => (DateTime?)o.OrderDate).FirstOrDefaultAsync();
        var now = DateTime.Now;
        return lastOrderDate.HasValue && lastOrderDate.Value < now ? lastOrderDate.Value : now;
    }

    // 설계서 5.2절 기간 해석표 — period가 없으면 defaultPeriod 사용.
    private static (DateTime From, DateTime To) ResolveRange(string? period, string defaultPeriod, DateTime now)
    {
        var p = string.IsNullOrEmpty(period) || period == "none" ? defaultPeriod : period;
        DateTime MondayOf(DateTime d) => d.Date.AddDays(-(int)(d.DayOfWeek == DayOfWeek.Sunday ? 6 : (int)d.DayOfWeek - 1));

        return p switch
        {
            "today" => (now.Date, now),
            "yesterday" => (now.Date.AddDays(-1), now.Date),
            "this_week" => (MondayOf(now), now),
            "last_week" => (MondayOf(now).AddDays(-7), MondayOf(now)),
            "this_month" => (new DateTime(now.Year, now.Month, 1), now),
            "last_month" => (new DateTime(now.Year, now.Month, 1).AddMonths(-1), new DateTime(now.Year, now.Month, 1)),
            "last_7d" => (now.AddDays(-7), now),
            "last_30d" => (now.AddDays(-30), now),
            _ => (now.AddDays(-7), now)
        };
    }

    private async Task<LookupResponseDto> RunReturnsByCategoryAsync(string? period)
    {
        var now = await ResolveNowAsync();
        var (fromDate, toDate) = ResolveRange(period, "this_week", now);

        // R05(쇼룸 체험 후 사이즈 변경)는 반품율 통계에서 분리 — 설계서 4.2절/각주 2.
        // 참고: from/to를 로컬 변수명으로 쓰면 LINQ 쿼리 문법(from...in...)과 겹쳐서
        // 컴파일 에러(CS1525)가 나서 fromDate/toDate로 바꿨다.
        var query =
            from r in _db.ReturnRequests
            join s in _db.Skus on r.SkuCode equals s.SkuCode
            join p in _db.Products on s.ProductId equals p.ProductId
            where r.RequestDate >= fromDate && r.RequestDate < toDate && r.ReasonCode != "R05"
            group r by p.CategoryCode into g
            orderby g.Count() descending
            select new { Label = g.Key, Cnt = g.Count() };

        var rows = await query.ToListAsync();
        var total = rows.Sum(r => r.Cnt);

        var r05Count = await _db.ReturnRequests.CountAsync(r => r.RequestDate >= fromDate && r.RequestDate < toDate && r.ReasonCode == "R05");

        return new LookupResponseDto
        {
            Type = "data",
            QuestionId = "returns_by_category",
            Title = "이번 주 반품 많은 카테고리",
            RangeFrom = fromDate.ToString("yyyy-MM-ddTHH:mm:ss"),
            RangeTo = toDate.ToString("yyyy-MM-ddTHH:mm:ss"),
            Columns = new List<string> { "카테고리", "건수", "비중" },
            Rows = rows.Select(r => new LookupRowDto
            {
                Label = r.Label,
                Values = new List<string> { $"{r.Cnt}건", total > 0 ? $"{(double)r.Cnt / total * 100:F0}%" : "0%" }
            }).ToList(),
            Warnings = r05Count > 0 ? new List<string> { $"R05(쇼룸 체험) {r05Count}건은 별도" } : new List<string>()
        };
    }

    private async Task<LookupResponseDto> RunTop5RiskSkuAsync()
    {
        // Dataverse 기준(설계서 4.2절) — SQL이 아니라 기존 DataverseService로 읽는다.
        var all = await _dataverseService.GetReorderRecommendationsAsync();
        var top5 = all.Where(r => r.Status == ReorderStatus.Pending)
            .OrderByDescending(r => r.RiskScore ?? 0)
            .Take(5)
            .ToList();

        return new LookupResponseDto
        {
            Type = "data",
            QuestionId = "top5_risk_sku",
            Title = "가장 위험한 SKU 5개",
            Columns = new List<string> { "SKU", "위험도", "추천수량" },
            Rows = top5.Select(r => new LookupRowDto
            {
                Label = r.SkuCode ?? "",
                Values = new List<string> { $"{r.RiskScore ?? 0}", $"{r.RecommendedQty ?? 0}개" }
            }).ToList()
        };
    }

    private async Task<LookupResponseDto> RunRevenueByChannelAsync(string? period)
    {
        var now = await ResolveNowAsync();
        var (fromDate, toDate) = ResolveRange(period, "this_month", now);

        var query =
            from o in _db.Orders
            join c in _db.Channels on o.ChannelId equals c.ChannelId
            where o.OrderDate >= fromDate && o.OrderDate < toDate
            group o by c.Name into g
            orderby g.Sum(x => x.TotalAmount ?? 0) descending
            select new { Label = g.Key, Revenue = g.Sum(x => x.TotalAmount ?? 0), Orders = g.Count() };

        var rows = await query.ToListAsync();

        return new LookupResponseDto
        {
            Type = "data",
            QuestionId = "revenue_by_channel",
            Title = "이번 달 채널별 매출",
            RangeFrom = fromDate.ToString("yyyy-MM-ddTHH:mm:ss"),
            RangeTo = toDate.ToString("yyyy-MM-ddTHH:mm:ss"),
            Columns = new List<string> { "채널", "매출", "주문 수" },
            Rows = rows.Select(r => new LookupRowDto
            {
                Label = r.Label,
                Values = new List<string> { $"₩{r.Revenue:N0}", $"{r.Orders}건" }
            }).ToList()
        };
    }

    private async Task<LookupResponseDto> RunAvgSalesByTierAsync(string? period)
    {
        var now = await ResolveNowAsync();
        var (fromDate, toDate) = ResolveRange(period, "last_30d", now);
        var days = Math.Max(1, (toDate - fromDate).TotalDays);

        // EF Core가 그룹 안에서 distinct count/나눗셈을 SQL로 잘 못 옮기는 경우가 있어,
        // SKU 목록 join까지만 SQL로 가져오고 티어별 집계는 메모리에서 한다.
        var skuSalesJoined = await (
            from oi in _db.OrderItems
            join o in _db.Orders on oi.OrderId equals o.OrderId
            join s in _db.Skus on oi.SkuCode equals s.SkuCode
            join p in _db.Products on s.ProductId equals p.ProductId
            where o.OrderDate >= fromDate && o.OrderDate < toDate
            select new { oi.SkuCode, oi.Qty, p.PopularityTier }
        ).ToListAsync();

        var rows = skuSalesJoined
            .GroupBy(x => x.PopularityTier ?? "미분류")
            .Select(g => new
            {
                Label = g.Key,
                TotalQty = g.Sum(x => x.Qty),
                SkuCount = g.Select(x => x.SkuCode).Distinct().Count()
            })
            .OrderByDescending(x => x.SkuCount > 0 ? x.TotalQty / (double)x.SkuCount : 0)
            .ToList();

        return new LookupResponseDto
        {
            Type = "data",
            QuestionId = "avg_sales_by_tier",
            Title = "인기도 티어별 평균 판매량",
            RangeFrom = fromDate.ToString("yyyy-MM-ddTHH:mm:ss"),
            RangeTo = toDate.ToString("yyyy-MM-ddTHH:mm:ss"),
            Columns = new List<string> { "티어", "SKU당 일평균" },
            Rows = rows.Select(r => new LookupRowDto
            {
                Label = r.Label,
                Values = new List<string> { $"{(r.SkuCount > 0 ? r.TotalQty / r.SkuCount / days : 0):F1}개" }
            }).ToList()
        };
    }
}
