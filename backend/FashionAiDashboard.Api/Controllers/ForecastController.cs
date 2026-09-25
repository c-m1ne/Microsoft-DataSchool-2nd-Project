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
}
