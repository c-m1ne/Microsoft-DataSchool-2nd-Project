using FashionAiDashboard.Api.Data;
using FashionAiDashboard.Api.Models.Forecast;
using Microsoft.EntityFrameworkCore;

namespace FashionAiDashboard.Api.Services;

// 예측대조 탭 설계서(나경, 2026-09-25) 6~7절 그대로 구현.
// - 6절 규칙: 날짜 D의 예측 = cutoff < D인 실행 중 가장 최근 것의 forecast_date=D 값.
//   OUTER APPLY SQL 대신, 데이터량이 작아서(최대 몇 달치) 후보를 메모리로 가져와 C#에서 고른다.
// - 7절 API 응답 형태 그대로.
// - 2026-09-27 추가: 카테고리 필터(예측대조 화면)가 상단 차트에 반영 안 되던 문제 — 나경님이
//   만들어 둔 v_forecast_category_daily 뷰(전체 예측 × 카테고리 비중, 참고값)를 그대로 조회해서
//   해결. 평균 오차율(MAPE) 요약 카드는 나경님 요청대로 카테고리와 무관하게 항상 전체 기준 유지.
public class ForecastService : IForecastService
{
    // 설계서 3절/각주 2 — 검증(8/21~9/20) / 운영(9/21~) 경계선. 발표 시나리오 고정값.
    private static readonly DateTime ValidationCutoffDate = new(2026, 9, 20);

    // 설계서 각주 2 — 고정 공식(M0) 합계는 하루 약 4,924개로 일정해서 저장하지 않고 상수로 계산.
    private const int FixedFormulaDailyTotal = 4924;

    private const string Model = "M2+";

    // 카테고리 필터의 "전체"는 카테고리 구분 없는 원본 집계 예측을 그대로 쓴다(참고값 아님).
    private const string AllCategoriesCode = "전체";

    private readonly FashionAiDbContext _db;

    public ForecastService(FashionAiDbContext db)
    {
        _db = db;
    }

    private record RawPoint(DateTime Date, int Actual, int? Predicted, DateTime? Cutoff);

    // 참고: from/to를 로컬 변수명으로 쓰면 LINQ 쿼리 문법(from...in...)과 겹쳐서
    // 컴파일 에러(CS1525)가 나서 fromDate/toDate로 바꿨다.
    private async Task<List<RawPoint>> BuildPointsAsync(DateTime fromDate, DateTime toDate)
    {
        var actualsByDate = await _db.ActualDailyView
            .Where(r => r.SalesDate >= fromDate && r.SalesDate <= toDate)
            .GroupBy(r => r.SalesDate)
            .Select(g => new { Date = g.Key, Qty = g.Sum(x => x.Qty) })
            .ToDictionaryAsync(x => x.Date, x => x.Qty);

        var candidates = await (
            from d in _db.ForecastDaily
            join r in _db.ForecastRuns on d.RunId equals r.RunId
            where r.Model == Model && d.ForecastDate >= fromDate && d.ForecastDate <= toDate
            select new { d.ForecastDate, d.Yhat, r.Cutoff }
        ).ToListAsync();

        var bestByDate = candidates
            .GroupBy(x => x.ForecastDate)
            .ToDictionary(
                g => g.Key,
                g => g.Where(x => x.Cutoff < g.Key)
                      .OrderByDescending(x => x.Cutoff)
                      .Select(x => new { x.Yhat, x.Cutoff })
                      .FirstOrDefault());

        var points = new List<RawPoint>();
        for (var date = fromDate.Date; date <= toDate.Date; date = date.AddDays(1))
        {
            actualsByDate.TryGetValue(date, out var actual);
            bestByDate.TryGetValue(date, out var best);
            points.Add(new RawPoint(date, actual, best?.Yhat, best?.Cutoff));
        }
        return points;
    }

    public async Task<ForecastCompareResponseDto> GetCompareAsync(DateTime from, DateTime to)
    {
        var points = await BuildPointsAsync(from, to);

        return new ForecastCompareResponseDto
        {
            From = from.ToString("yyyy-MM-dd"),
            To = to.ToString("yyyy-MM-dd"),
            Points = points.Select(p => new ForecastComparePointDto
            {
                Date = p.Date.ToString("yyyy-MM-dd"),
                Actual = p.Actual,
                Predicted = p.Predicted,
                PredictedConst = FixedFormulaDailyTotal,
                Cutoff = p.Cutoff?.ToString("yyyy-MM-dd"),
                Period = p.Date <= ValidationCutoffDate ? "검증" : "운영"
            }).ToList()
        };
    }

    public async Task<ForecastSummaryDto> GetSummaryAsync(DateTime from, DateTime to)
    {
        var points = await BuildPointsAsync(from, to);

        // 주(월~일) 단위로 묶어서 주 × 전체 MAPE를 구하고, 주간 값을 평균한다.
        DateTime WeekStart(DateTime d) => d.AddDays(-(int)(d.DayOfWeek == DayOfWeek.Sunday ? 6 : (int)d.DayOfWeek - 1));

        var weeklyMapesM2Plus = new List<double>();
        var weeklyMapesConst = new List<double>();

        foreach (var week in points.GroupBy(p => WeekStart(p.Date)))
        {
            // 예측이 없는 날은 그 주 계산에서 뺀다(설계서 7.2절).
            var withForecast = week.Where(p => p.Predicted.HasValue).ToList();
            if (withForecast.Count > 0)
            {
                var sumActual = withForecast.Sum(p => p.Actual);
                var sumPredicted = withForecast.Sum(p => p.Predicted!.Value);
                if (sumActual > 0)
                    weeklyMapesM2Plus.Add(Math.Abs(sumActual - sumPredicted) / (double)sumActual * 100);
            }

            // 고정 공식은 매일 값이 있으므로 전체 날짜로 계산.
            var sumActualAll = week.Sum(p => p.Actual);
            var sumConst = week.Sum(_ => FixedFormulaDailyTotal);
            if (sumActualAll > 0)
                weeklyMapesConst.Add(Math.Abs(sumActualAll - sumConst) / (double)sumActualAll * 100);
        }

        var weeklyMapeM2Plus = weeklyMapesM2Plus.Count > 0 ? Math.Round(weeklyMapesM2Plus.Average(), 1) : 0;
        var weeklyMapeConst = weeklyMapesConst.Count > 0 ? Math.Round(weeklyMapesConst.Average(), 1) : 0;
        var achievementRate = (int)Math.Round((100 - weeklyMapeM2Plus) / 85 * 100);

        var lastCutoff = await _db.ForecastRuns.OrderByDescending(r => r.Cutoff).Select(r => (DateTime?)r.Cutoff).FirstOrDefaultAsync();
        var actualUntil = await _db.ActualDailyView.OrderByDescending(r => r.SalesDate).Select(r => (DateTime?)r.SalesDate).FirstOrDefaultAsync();

        return new ForecastSummaryDto
        {
            From = from.ToString("yyyy-MM-dd"),
            To = to.ToString("yyyy-MM-dd"),
            Period = to.Date <= ValidationCutoffDate ? "검증" : "운영",
            WeeklyMapeM2Plus = weeklyMapeM2Plus,
            WeeklyMapeConst = weeklyMapeConst,
            AchievementRatePercent = achievementRate,
            LastCutoff = lastCutoff?.ToString("yyyy-MM-dd"),
            ActualUntil = actualUntil?.ToString("yyyy-MM-dd")
        };
    }

    public async Task<List<ForecastRunDto>> GetRunsAsync()
    {
        var runs = await _db.ForecastRuns.OrderByDescending(r => r.Cutoff).ToListAsync();
        return runs.Select(r => new ForecastRunDto
        {
            RunId = r.RunId,
            Cutoff = r.Cutoff.ToString("yyyy-MM-dd"),
            Source = r.Source,
            BacktestWeekMape = r.BacktestWeekMape
        }).ToList();
    }

    public async Task<ForecastCategoryCompareResponseDto> GetCategoryCompareAsync(DateTime from, DateTime to, string categoryCode)
    {
        // "전체"는 카테고리 구분이 없는 원본 집계 예측(forecast_daily)을 그대로 재사용한다 —
        // 참고값이 아니라 진짜 예측값이므로 IsEstimated=false.
        if (categoryCode == AllCategoriesCode)
        {
            var overall = await GetCompareAsync(from, to);
            return new ForecastCategoryCompareResponseDto
            {
                From = overall.From,
                To = overall.To,
                CategoryCode = categoryCode,
                IsEstimated = false,
                Points = overall.Points.Select(p => new ForecastCategoryComparePointDto
                {
                    Date = p.Date,
                    Actual = p.Actual,
                    Predicted = p.Predicted,
                    Cutoff = p.Cutoff,
                    Period = p.Period
                }).ToList()
            };
        }

        var candidates = await _db.ForecastCategoryDaily
            .Where(r => r.CategoryCode == categoryCode && r.SalesDate >= from && r.SalesDate <= to)
            .ToListAsync();

        // 집계 예측과 같은 규칙(설계서 6절): 날짜 D의 값은 cutoff < D인 것 중 가장 최근 것을 쓴다.
        var bestByDate = candidates
            .GroupBy(x => x.SalesDate)
            .ToDictionary(
                g => g.Key,
                g => g.Where(x => x.Cutoff < g.Key)
                      .OrderByDescending(x => x.Cutoff)
                      .FirstOrDefault());

        var points = new List<ForecastCategoryComparePointDto>();
        for (var date = from.Date; date <= to.Date; date = date.AddDays(1))
        {
            bestByDate.TryGetValue(date, out var best);
            points.Add(new ForecastCategoryComparePointDto
            {
                Date = date.ToString("yyyy-MM-dd"),
                Actual = best?.Actual ?? 0,
                Predicted = best?.Predicted,
                Cutoff = best?.Cutoff.ToString("yyyy-MM-dd"),
                Period = date <= ValidationCutoffDate ? "검증" : "운영"
            });
        }

        return new ForecastCategoryCompareResponseDto
        {
            From = from.ToString("yyyy-MM-dd"),
            To = to.ToString("yyyy-MM-dd"),
            CategoryCode = categoryCode,
            IsEstimated = true,
            Points = points
        };
    }

    // 카테고리별 오차율 막대 그래프용 — 지금까지 Mock이던 것을 v_forecast_category_daily로 교체.
    // 카테고리 단위 화면(compare)과 다르게 여러 카테고리를 한 번에 봐야 해서, 기간 내 전체
    // 카테고리 행을 한 번에 읽고 C#에서 카테고리별로 나눠 cutoff<날짜 최신 규칙을 적용한다.
    // 막대 하나당 값 하나면 충분해서 주간 평균이 아니라 선택 기간 합산 기준 단일 MAPE로 계산한다.
    public async Task<List<ForecastCategoryErrorDto>> GetCategoryErrorSummaryAsync(DateTime from, DateTime to)
    {
        var rows = await _db.ForecastCategoryDaily
            .Where(r => r.SalesDate >= from && r.SalesDate <= to)
            .ToListAsync();

        var result = new List<ForecastCategoryErrorDto>();
        foreach (var group in rows.GroupBy(r => r.CategoryCode))
        {
            var bestByDate = group
                .GroupBy(x => x.SalesDate)
                .ToDictionary(
                    g => g.Key,
                    g => g.Where(x => x.Cutoff < g.Key)
                          .OrderByDescending(x => x.Cutoff)
                          .FirstOrDefault());

            var withForecast = bestByDate.Values.Where(v => v is not null).ToList();
            if (withForecast.Count == 0)
            {
                result.Add(new ForecastCategoryErrorDto { CategoryCode = group.Key, ErrorRatePercent = 0 });
                continue;
            }

            var sumActual = withForecast.Sum(v => v!.Actual);
            var sumPredicted = withForecast.Sum(v => v!.Predicted);
            var mape = sumActual > 0 ? Math.Abs(sumActual - sumPredicted) / (double)sumActual * 100 : 0;
            result.Add(new ForecastCategoryErrorDto { CategoryCode = group.Key, ErrorRatePercent = Math.Round(mape, 1) });
        }

        return result.OrderBy(r => r.CategoryCode).ToList();
    }
}
