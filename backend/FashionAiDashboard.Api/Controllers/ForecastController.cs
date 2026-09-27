using FashionAiDashboard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FashionAiDashboard.Api.Controllers;

// 예측대조 탭 설계서(나경, 2026-09-25) 7절 그대로. 날짜는 한국 시간 기준 yyyy-MM-dd.
[ApiController]
[Route("api/forecast")]
[Authorize]
public class ForecastController : ControllerBase
{
    private readonly IForecastService _forecastService;
    private readonly ILogger<ForecastController> _logger;

    public ForecastController(IForecastService forecastService, ILogger<ForecastController> logger)
    {
        _forecastService = forecastService;
        _logger = logger;
    }

    // GET /api/forecast/compare?from=2026-08-21&to=2026-09-29
    [HttpGet("compare")]
    public async Task<ActionResult<object>> Compare([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        try
        {
            var result = await _forecastService.GetCompareAsync(from.Date, to.Date);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "예측대조 compare 조회 실패");
            return StatusCode(500, new { message = "예측 대조 데이터를 가져오지 못했습니다." });
        }
    }

    // GET /api/forecast/summary?from=&to=
    [HttpGet("summary")]
    public async Task<ActionResult<object>> Summary([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        try
        {
            var result = await _forecastService.GetSummaryAsync(from.Date, to.Date);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "예측대조 summary 조회 실패");
            return StatusCode(500, new { message = "요약 데이터를 가져오지 못했습니다." });
        }
    }

    // GET /api/forecast/runs
    [HttpGet("runs")]
    public async Task<ActionResult<object>> Runs()
    {
        try
        {
            var result = await _forecastService.GetRunsAsync();
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "예측대조 runs 조회 실패");
            return StatusCode(500, new { message = "재학습 이력을 가져오지 못했습니다." });
        }
    }

    // GET /api/forecast/category-compare?from=&to=&category=TOP
    // 2026-09-27 추가 — 예측대조 화면 카테고리 필터가 상단 차트에 반영되도록.
    // category="전체"면 원본 집계 예측, 그 외엔 v_forecast_category_daily 기반 참고값을 반환한다.
    [HttpGet("category-compare")]
    public async Task<ActionResult<object>> CategoryCompare([FromQuery] DateTime from, [FromQuery] DateTime to, [FromQuery] string category)
    {
        try
        {
            var result = await _forecastService.GetCategoryCompareAsync(from.Date, to.Date, category);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "예측대조 category-compare 조회 실패");
            return StatusCode(500, new { message = "카테고리별 예측 대조 데이터를 가져오지 못했습니다." });
        }
    }

    // GET /api/forecast/category-error-summary?from=&to=
    // 2026-09-27 추가 — 카테고리별 오차율 막대 그래프를 Mock 대신 실데이터로 연동.
    [HttpGet("category-error-summary")]
    public async Task<ActionResult<object>> CategoryErrorSummary([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        try
        {
            var result = await _forecastService.GetCategoryErrorSummaryAsync(from.Date, to.Date);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "예측대조 category-error-summary 조회 실패");
            return StatusCode(500, new { message = "카테고리별 오차율 데이터를 가져오지 못했습니다." });
        }
    }
}
