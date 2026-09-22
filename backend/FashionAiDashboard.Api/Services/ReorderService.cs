using FashionAiDashboard.Api.Data;
using FashionAiDashboard.Api.Models.Reorder;
using Microsoft.EntityFrameworkCore;

namespace FashionAiDashboard.Api.Services;

public class ReorderService : IReorderService
{
    private readonly FashionAiDbContext _db;

    public ReorderService(FashionAiDbContext db)
    {
        _db = db;
    }

    public async Task<List<ReorderRecommendationDto>> GetAllAsync()
    {
        var records = await _db.ReorderRecommendations
            .AsNoTracking()
            .OrderByDescending(r => r.RiskScore)
            .ToListAsync();

        return await BuildDtosAsync(records);
    }

    public async Task<ReorderRecommendationDto?> GetByIdAsync(int id)
    {
        var record = await _db.ReorderRecommendations.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
        if (record is null) return null;

        var dtos = await BuildDtosAsync(new List<ReorderRecommendationRecord> { record });
        return dtos.FirstOrDefault();
    }

    public async Task<ReorderRecommendationDto?> ApproveAsync(int id, string decidedBy)
    {
        var record = await _db.ReorderRecommendations.FirstOrDefaultAsync(r => r.Id == id);
        if (record is null) return null;

        record.Status = RecommendationStatus.Approved;
        record.DecidedAt = DateTime.UtcNow;

        _db.ApprovalDecisions.Add(new ApprovalDecisionRecord
        {
            ReorderRecommendationId = id,
            Action = RecommendationStatus.Approved,
            Reason = "",
            DecidedBy = decidedBy,
            DecidedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        var dtos = await BuildDtosAsync(new List<ReorderRecommendationRecord> { record });
        return dtos.FirstOrDefault();
    }

    public async Task<ReorderRecommendationDto?> RejectAsync(int id, string reason, string decidedBy)
    {
        var record = await _db.ReorderRecommendations.FirstOrDefaultAsync(r => r.Id == id);
        if (record is null) return null;

        record.Status = RecommendationStatus.Rejected;
        record.DecidedAt = DateTime.UtcNow;

        _db.ApprovalDecisions.Add(new ApprovalDecisionRecord
        {
            ReorderRecommendationId = id,
            Action = RecommendationStatus.Rejected,
            Reason = reason,
            DecidedBy = decidedBy,
            DecidedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        var dtos = await BuildDtosAsync(new List<ReorderRecommendationRecord> { record });
        return dtos.FirstOrDefault();
    }

    // dbo.inventory + dbo.sku + dbo.product + dbo.order_item(최근 14일)을 기준으로
    // app.reorder_recommendation을 다시 계산해서 채운다.
    // 주의: risk_score 계산식은 프론트 MockDataService의 임시 로직(stockUrgency * popularityWeight)을
    // 그대로 옮긴 단순 버전이다 — 실제 예측 모델(4.4/4.5절, 현재 보류)로 교체 전까지의 잠정치.
    public async Task<int> RecalculateAsync()
    {
        var since = (await GetAnchorDateAsync()).AddDays(-13);

        var skus = await _db.Skus.AsNoTracking().ToListAsync();
        var inventoryBySku = await _db.Inventory.AsNoTracking()
            .ToDictionaryAsync(i => i.SkuCode);
        var productsById = await _db.Products.AsNoTracking()
            .ToDictionaryAsync(p => p.ProductId);

        var recentItems = await (
            from oi in _db.OrderItems.AsNoTracking()
            join o in _db.Orders.AsNoTracking() on oi.OrderId equals o.OrderId
            where o.OrderDate >= since
            select new { oi.SkuCode, oi.Qty }
        ).ToListAsync();

        var salesBySku = recentItems
            .GroupBy(x => x.SkuCode)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));

        var maxSales = salesBySku.Count > 0 ? salesBySku.Values.Max() : 0;

        // 인기도 등급 컷오프(상위 20% HERO / 다음 50% STEADY / 나머지 NICHE) 산출용 순위표
        var ranked = salesBySku.OrderByDescending(kv => kv.Value).ToList();
        var heroCutoff = (int)Math.Ceiling(ranked.Count * 0.2);
        var steadyCutoff = (int)Math.Ceiling(ranked.Count * 0.7);

        var existing = await _db.ReorderRecommendations.ToDictionaryAsync(r => r.SkuCode);
        var now = DateTime.UtcNow;
        var upserted = 0;

        foreach (var sku in skus)
        {
            if (!inventoryBySku.TryGetValue(sku.SkuCode, out var inv))
                continue; // 재고 정보 없는 SKU는 발주추천 대상에서 제외

            var recentSales = salesBySku.GetValueOrDefault(sku.SkuCode, 0);

            var netAvailable = inv.AvailableQty - inv.ReservedQty;
            var stockUrgency = Math.Round(
                Math.Clamp(1 - (double)netAvailable / Math.Max(inv.ReorderPoint, 1), 0, 1), 2);
            var popularityWeight = maxSales > 0
                ? Math.Round((double)recentSales / maxSales, 2)
                : 0;
            var riskScore = Math.Round(stockUrgency * popularityWeight, 2);

            var rank = ranked.FindIndex(kv => kv.Key == sku.SkuCode);
            var tier = rank >= 0 && rank < heroCutoff ? "HERO"
                : rank >= 0 && rank < steadyCutoff ? "STEADY"
                : "NICHE";

            var predictedDemand = (int)Math.Round(recentSales * (30.0 / 14.0));
            var recommendedQty = Math.Max(0, predictedDemand - netAvailable);

            var categoryCode = productsById.TryGetValue(sku.ProductId, out var product)
                ? product.CategoryCode
                : "";

            if (!existing.TryGetValue(sku.SkuCode, out var record))
            {
                record = new ReorderRecommendationRecord
                {
                    SkuCode = sku.SkuCode,
                    CreatedAt = now,
                    Status = RecommendationStatus.Pending
                };
                _db.ReorderRecommendations.Add(record);
            }

            record.CategoryCode = categoryCode;
            record.ColorCode = sku.ColorCode;
            record.Size = sku.Size;
            record.PopularityTier = tier;
            record.StockUrgency = stockUrgency;
            record.PopularityWeight = popularityWeight;
            record.RiskScore = riskScore;
            record.PredictedDemand = predictedDemand;
            record.RecommendedQty = recommendedQty;
            record.AvailableQty = inv.AvailableQty;
            record.ReservedQty = inv.ReservedQty;
            record.SafetyStock = inv.SafetyStock;
            record.ReorderPoint = inv.ReorderPoint;

            upserted++;
        }

        await _db.SaveChangesAsync();
        return upserted;
    }

    // 레코드 1건마다 개별 쿼리(판매 이력/승인 이력)를 날리던 예전 방식은
    // GetAllAsync처럼 수백 건을 한 번에 조회할 때 N+1 문제로 심하게 느려진다.
    // 판매 이력/승인 이력을 딱 한 번씩만 조회해서 메모리에서 매핑한다.
    private async Task<List<ReorderRecommendationDto>> BuildDtosAsync(List<ReorderRecommendationRecord> records)
    {
        if (records.Count == 0) return new List<ReorderRecommendationDto>();

        var since = (await GetAnchorDateAsync()).AddDays(-13);
        var skuCodes = records.Select(r => r.SkuCode).Distinct().ToList();
        var recommendationIds = records.Select(r => r.Id).ToList();

        var recentItems = await (
            from oi in _db.OrderItems.AsNoTracking()
            join o in _db.Orders.AsNoTracking() on oi.OrderId equals o.OrderId
            where o.OrderDate >= since && skuCodes.Contains(oi.SkuCode)
            select new { oi.SkuCode, o.OrderDate, oi.Qty }
        ).ToListAsync();

        var salesBySku = recentItems
            .GroupBy(x => x.SkuCode)
            .ToDictionary(
                g => g.Key,
                g => g.GroupBy(x => x.OrderDate.Date).ToDictionary(d => d.Key, d => d.Sum(x => x.Qty)));

        var lastDecisions = await _db.ApprovalDecisions.AsNoTracking()
            .Where(d => recommendationIds.Contains(d.ReorderRecommendationId))
            .ToListAsync();
        var lastDecisionById = lastDecisions
            .GroupBy(d => d.ReorderRecommendationId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(d => d.DecidedAt).First());

        return records
            .Select(r => BuildDto(
                r,
                since,
                salesBySku.GetValueOrDefault(r.SkuCode),
                lastDecisionById.GetValueOrDefault(r.Id)))
            .ToList();
    }

    private static ReorderRecommendationDto BuildDto(
        ReorderRecommendationRecord r,
        DateTime since,
        Dictionary<DateTime, int>? dailySales,
        ApprovalDecisionRecord? lastDecision)
    {
        var recentSales = Enumerable.Range(0, 14)
            .Select(offset => dailySales?.GetValueOrDefault(since.AddDays(offset), 0) ?? 0)
            .ToList();

        return new ReorderRecommendationDto
        {
            Id = r.Id,
            SkuCode = r.SkuCode,
            // TODO: product 테이블에 실제 상품명 컬럼(예: product_name/style_name)이 있으면 그걸로 교체.
            // 기획서 4.1절엔 product_id/category_code만 문서화되어 있어 우선 조합 표기로 대체.
            StyleName = $"{r.CategoryCode} {r.ColorCode} {r.Size}".Trim(),
            CategoryCode = r.CategoryCode,
            ColorCode = r.ColorCode,
            Size = r.Size,
            PopularityTier = r.PopularityTier,
            RiskScore = r.RiskScore,
            PredictedDemand = r.PredictedDemand,
            RecommendedQty = r.RecommendedQty,
            Status = r.Status.ToString(),
            CreatedAt = r.CreatedAt,
            DecidedAt = r.DecidedAt,
            RejectionReason = lastDecision?.Reason ?? "",
            StockUrgency = r.StockUrgency,
            PopularityWeight = r.PopularityWeight,
            AvailableQty = r.AvailableQty,
            ReservedQty = r.ReservedQty,
            SafetyStock = r.SafetyStock,
            ReorderPoint = r.ReorderPoint,
            RecentSales = recentSales
        };
    }

    // "지금"을 시스템 시계가 아니라 실제 주문 데이터의 마지막 날짜로 삼는다.
    // 이 DB는 8/20까지의 스냅샷 데이터라, DateTime.UtcNow 기준으로 "최근 14일"을
    // 계산하면 실제 주문 데이터 범위를 완전히 벗어나 recentSales/위험도가 전부 0으로 나온다.
    private async Task<DateTime> GetAnchorDateAsync()
    {
        var maxDate = await _db.Orders.AsNoTracking().MaxAsync(o => (DateTime?)o.OrderDate);
        return (maxDate ?? DateTime.UtcNow).Date;
    }
}
