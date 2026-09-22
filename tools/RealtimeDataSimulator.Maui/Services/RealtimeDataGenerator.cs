using System.Data;

namespace RealtimeDataSimulator.Maui.Services;

public record SkuInfo(string SkuCode, string ProductId, string CategoryCode, decimal Price, int ReorderPoint);
public record FactoryInfo(int FactoryId, int LeadTimeDays);

// 실시간 데이터 생성 로직.
//
// 스키마 주석:
//  - orders / order_item / product / sku / inventory 5개 테이블의 컬럼명은
//    backend의 Models/Reorder/OperationalEntities.cs에 EF로 매핑되어 있어 확인된 값이다.
//  - customer / channel / store / factory / return_request / inventory_ledger /
//    purchase_order / po_item 의 컬럼명은 Power BI 모델 뷰 화면에서 직접 읽어 확인한 값으로,
//    실제 DB와 한두 글자라도 다르면 실행 시 SqlException이 난다. 그럴 땐 이 파일의 해당
//    SQL 문자열만 고치면 된다 (로직 구조는 안 건드려도 됨).
//  - inventory 테이블에 defective_qty / pending_return_qty / last_updated 컬럼이 있다는 것도
//    모델 뷰에서 확인했다. reorder_point는 EF로 확인됨.
public class RealtimeDataGenerator
{
    private readonly SqlTableLoader _db;
    private readonly Random _rng = new();

    private List<SkuInfo> _skus = new();
    private List<string> _customerIds = new();
    private List<int> _channelIds = new();
    private List<int> _storeIds = new();
    private List<FactoryInfo> _factories = new();

    public RealtimeDataGenerator(SqlTableLoader db)
    {
        _db = db;
    }

    // 대시보드에서 실측된 카테고리별 매출 비중을 그대로 표본 가중치로 재사용한다.
    // (홈 대시보드 "매출액" 도넛 차트: 상의 29.5%, 아우터 26.63%, 하의 23.85%,
    //  컬러베이직 16.29%, 원피스 2.55%, 액세서리 나머지)
    private static readonly (string Code, double Weight)[] CategoryWeights =
    {
        ("TOP", 0.2950), ("OUT", 0.2663), ("PNT", 0.2385),
        ("CLR", 0.1629), ("DRS", 0.0255), ("ACC", 0.0118),
    };

    // "반품 현황" 막대 차트 실측 비중: 사이즈 안맞음 > 단순변심 > 색상/이미지 상이 > 불량/하자 > 쇼룸 재구매
    private static readonly (string Code, double Weight)[] ReturnReasonWeights =
    {
        ("R01", 0.40), ("R03", 0.25), ("R02", 0.15), ("R04", 0.10), ("R05", 0.10),
    };

    public void LoadReferenceData()
    {
        var skuTable = _db.Load(@"
            SELECT s.sku_code, s.product_id, p.category_code,
                   ISNULL(s.price, 0) AS price, ISNULL(i.reorder_point, 0) AS reorder_point
            FROM sku s
            JOIN product p ON p.product_id = s.product_id
            LEFT JOIN inventory i ON i.sku_code = s.sku_code");

        _skus = skuTable.Rows.Cast<DataRow>().Select(r => new SkuInfo(
            (string)r["sku_code"],
            (string)r["product_id"],
            (string)r["category_code"],
            Convert.ToDecimal(r["price"]),
            Convert.ToInt32(r["reorder_point"])
        )).ToList();

        _customerIds = _db.Load("SELECT customer_id FROM customer")
            .Rows.Cast<DataRow>().Select(r => (string)r["customer_id"]).ToList();

        _channelIds = _db.Load("SELECT channel_id FROM channel")
            .Rows.Cast<DataRow>().Select(r => Convert.ToInt32(r["channel_id"])).ToList();

        _storeIds = _db.Load("SELECT store_id FROM store")
            .Rows.Cast<DataRow>().Select(r => Convert.ToInt32(r["store_id"])).ToList();

        _factories = _db.Load("SELECT factory_id, lead_time_days FROM factory")
            .Rows.Cast<DataRow>()
            .Select(r => new FactoryInfo(Convert.ToInt32(r["factory_id"]), Convert.ToInt32(r["lead_time_days"])))
            .ToList();
    }

    public int ReferenceRowCount => _skus.Count + _customerIds.Count + _channelIds.Count + _storeIds.Count;

    // 이벤트 종류를 가중 랜덤으로 하나 골라 실행하고, 로그 한 줄을 돌려준다.
    // 신규 주문 65% / 반품 15% / 재고 조정(불량 발견) 10% / 발주-입고 10%
    public string GenerateOneEvent()
    {
        var roll = _rng.NextDouble();
        try
        {
            if (roll < 0.65) return CreateOrder();
            if (roll < 0.80) return CreateReturn();
            if (roll < 0.90) return AdjustInventory();
            return CheckAndRestock();
        }
        catch (Exception ex)
        {
            return $"[오류] {ex.Message}";
        }
    }

    private SkuInfo PickSkuByCategoryWeight()
    {
        if (_skus.Count == 0) throw new InvalidOperationException("SKU 참조 데이터가 비어 있음 (초기화를 먼저 실행하세요)");

        var r = _rng.NextDouble();
        var acc = 0.0;
        var chosenCategory = CategoryWeights[^1].Code;
        foreach (var (code, weight) in CategoryWeights)
        {
            acc += weight;
            if (r <= acc) { chosenCategory = code; break; }
        }

        var pool = _skus.Where(s => s.CategoryCode == chosenCategory).ToList();
        if (pool.Count == 0) pool = _skus;
        return pool[_rng.Next(pool.Count)];
    }

    private string PickReturnReason()
    {
        var r = _rng.NextDouble();
        var acc = 0.0;
        foreach (var (code, weight) in ReturnReasonWeights)
        {
            acc += weight;
            if (r <= acc) return code;
        }
        return ReturnReasonWeights[^1].Code;
    }

    // 1) 신규 주문: 고객/채널/매장을 무작위로 고르고, 1~3개 SKU를 담아
    //    orders + order_item 을 적재한 뒤 그만큼 inventory.available_qty를 차감하고
    //    inventory_ledger에 SALE 이력을 남긴다.
    private string CreateOrder()
    {
        if (_customerIds.Count == 0) throw new InvalidOperationException("고객 참조 데이터가 비어 있음 (초기화를 먼저 실행하세요)");

        var customerId = _customerIds[_rng.Next(_customerIds.Count)];
        object? channelId = _channelIds.Count > 0 ? _channelIds[_rng.Next(_channelIds.Count)] : null;
        object? storeId = _storeIds.Count > 0 ? _storeIds[_rng.Next(_storeIds.Count)] : null;

        var orderId = _db.ExecuteScalarInt(@"
            INSERT INTO orders (order_date, customer_id, channel_id, store_id, status, total_amount)
            OUTPUT INSERTED.order_id
            VALUES (@date, @customerId, @channelId, @storeId, @status, 0)",
            new Dictionary<string, object?>
            {
                ["@date"] = DateTime.Now,
                ["@customerId"] = customerId,
                ["@channelId"] = channelId,
                ["@storeId"] = storeId,
                ["@status"] = "결제완료",
            });

        var itemCount = _rng.Next(1, 4);
        decimal total = 0;
        var lineDescriptions = new List<string>();

        for (var i = 0; i < itemCount; i++)
        {
            var sku = PickSkuByCategoryWeight();
            var qty = _rng.Next(1, 3);

            _db.Execute(@"
                INSERT INTO order_item (order_id, sku_code, qty)
                VALUES (@orderId, @skuCode, @qty)",
                new Dictionary<string, object?> { ["@orderId"] = orderId, ["@skuCode"] = sku.SkuCode, ["@qty"] = qty });

            _db.Execute(@"
                UPDATE inventory
                SET available_qty = available_qty - @qty, last_updated = @now
                WHERE sku_code = @skuCode",
                new Dictionary<string, object?> { ["@qty"] = qty, ["@skuCode"] = sku.SkuCode, ["@now"] = DateTime.Now });

            _db.Execute(@"
                INSERT INTO inventory_ledger (sku_code, movement_type, qty_change, movement_date, reference_id)
                VALUES (@skuCode, 'SALE', @change, @now, @refId)",
                new Dictionary<string, object?>
                {
                    ["@skuCode"] = sku.SkuCode, ["@change"] = -qty, ["@now"] = DateTime.Now, ["@refId"] = orderId,
                });

            total += sku.Price * qty;
            lineDescriptions.Add($"{sku.SkuCode}×{qty}");
        }

        _db.Execute("UPDATE orders SET total_amount = @total WHERE order_id = @orderId",
            new Dictionary<string, object?> { ["@total"] = total, ["@orderId"] = orderId });

        return $"[주문] #{orderId} 생성 — {string.Join(", ", lineDescriptions)} (합계 {total:N0}원)";
    }

    // 2) 반품: 최근 order_item 중 하나를 골라 return_request를 적재하고,
    //    inventory.pending_return_qty를 늘린 뒤 RETURN_PENDING 이력을 남긴다.
    //    (실제 재입고 승인/거절 처리는 범위 밖 — 상태값만 "접수"로 남김)
    private string CreateReturn()
    {
        var recent = _db.Load("SELECT TOP 50 order_id, sku_code FROM order_item ORDER BY order_item_id DESC");
        if (recent.Rows.Count == 0) return "[정보] 반품 생성을 건너뜀 (최근 주문 품목 없음)";

        var row = recent.Rows[_rng.Next(recent.Rows.Count)];
        var orderId = Convert.ToInt32(row["order_id"]);
        var skuCode = (string)row["sku_code"];
        var reason = PickReturnReason();

        var returnId = _db.ExecuteScalarInt(@"
            INSERT INTO return_request (order_id, sku_code, reason_code, request_date, status)
            OUTPUT INSERTED.return_id
            VALUES (@orderId, @skuCode, @reason, @now, @status)",
            new Dictionary<string, object?>
            {
                ["@orderId"] = orderId, ["@skuCode"] = skuCode, ["@reason"] = reason,
                ["@now"] = DateTime.Now, ["@status"] = "접수",
            });

        _db.Execute(@"
            UPDATE inventory
            SET pending_return_qty = pending_return_qty + 1, last_updated = @now
            WHERE sku_code = @skuCode",
            new Dictionary<string, object?> { ["@skuCode"] = skuCode, ["@now"] = DateTime.Now });

        _db.Execute(@"
            INSERT INTO inventory_ledger (sku_code, movement_type, qty_change, movement_date, reference_id)
            VALUES (@skuCode, 'RETURN_PENDING', 1, @now, @refId)",
            new Dictionary<string, object?> { ["@skuCode"] = skuCode, ["@now"] = DateTime.Now, ["@refId"] = returnId });

        return $"[반품] #{returnId} 접수 — 주문 #{orderId} / {skuCode} / 사유 {reason}";
    }

    // 3) 재고 조정: 임의의 SKU에서 소량 불량이 발견된 것으로 가정하고
    //    defective_qty를 늘리고 available_qty를 그만큼 줄인다.
    private string AdjustInventory()
    {
        if (_skus.Count == 0) throw new InvalidOperationException("SKU 참조 데이터가 비어 있음");

        var sku = _skus[_rng.Next(_skus.Count)];
        var delta = _rng.Next(1, 3);

        _db.Execute(@"
            UPDATE inventory
            SET defective_qty = defective_qty + @delta,
                available_qty = available_qty - @delta,
                last_updated = @now
            WHERE sku_code = @skuCode",
            new Dictionary<string, object?> { ["@delta"] = delta, ["@skuCode"] = sku.SkuCode, ["@now"] = DateTime.Now });

        _db.Execute(@"
            INSERT INTO inventory_ledger (sku_code, movement_type, qty_change, movement_date, reference_id)
            VALUES (@skuCode, 'DEFECTIVE_FOUND', @change, @now, NULL)",
            new Dictionary<string, object?> { ["@skuCode"] = sku.SkuCode, ["@change"] = -delta, ["@now"] = DateTime.Now });

        return $"[재고조정] {sku.SkuCode} 불량 {delta}개 발견 — 가용재고 차감";
    }

    // 4) 발주/입고: 리오더포인트 이하로 떨어진 SKU가 있으면 purchase_order + po_item을
    //    적재한다. 실제 리드타임(factory.lead_time_days)만큼 기다리지 않고,
    //    데모 목적으로 곧바로 입고 처리까지 한 번에 수행한다.
    //    (실제 운영 로직이라면 '발주' 상태로만 남기고, 별도 배치가 expected_arrival_date
    //     경과 여부를 체크해 입고 처리하는 2단계 구조가 맞다.)
    private string CheckAndRestock()
    {
        var low = _db.Load("SELECT sku_code, available_qty, reorder_point FROM inventory WHERE available_qty <= reorder_point");
        if (low.Rows.Count == 0) return "[정보] 리오더포인트 이하 SKU 없음 — 발주 스킵";
        if (_factories.Count == 0) return "[경고] 공장 참조 데이터가 없어 발주할 수 없음";

        var row = low.Rows[_rng.Next(low.Rows.Count)];
        var skuCode = (string)row["sku_code"];
        var factory = _factories[_rng.Next(_factories.Count)];
        const int restockQty = 150; // 목표재발주량 — 정책값이 정해지면 SKU/카테고리별로 대체

        var poId = _db.ExecuteScalarInt(@"
            INSERT INTO purchase_order (factory_id, order_date, expected_arrival_date, status)
            OUTPUT INSERTED.po_id
            VALUES (@factoryId, @now, @eta, @status)",
            new Dictionary<string, object?>
            {
                ["@factoryId"] = factory.FactoryId, ["@now"] = DateTime.Now,
                ["@eta"] = DateTime.Now.AddDays(factory.LeadTimeDays), ["@status"] = "발주",
            });

        _db.Execute(@"
            INSERT INTO po_item (po_id, sku_code, qty, unit_cost)
            VALUES (@poId, @skuCode, @qty, 0)",
            new Dictionary<string, object?> { ["@poId"] = poId, ["@skuCode"] = skuCode, ["@qty"] = restockQty });

        _db.Execute(@"
            UPDATE inventory SET available_qty = available_qty + @qty, last_updated = @now
            WHERE sku_code = @skuCode",
            new Dictionary<string, object?> { ["@qty"] = restockQty, ["@skuCode"] = skuCode, ["@now"] = DateTime.Now });

        _db.Execute("UPDATE purchase_order SET status = '입고완료' WHERE po_id = @poId",
            new Dictionary<string, object?> { ["@poId"] = poId });

        _db.Execute(@"
            INSERT INTO inventory_ledger (sku_code, movement_type, qty_change, movement_date, reference_id)
            VALUES (@skuCode, 'RESTOCK', @qty, @now, @refId)",
            new Dictionary<string, object?>
            {
                ["@skuCode"] = skuCode, ["@qty"] = restockQty, ["@now"] = DateTime.Now, ["@refId"] = poId,
            });

        return $"[발주/입고] PO#{poId} — {skuCode} {restockQty}개 (공장#{factory.FactoryId}, 리드타임 {factory.LeadTimeDays}일 → 데모용 즉시 입고)";
    }
}
