using Microsoft.AspNetCore.Mvc;
using NptLite.Gns.Exceptions;
using NptLite.Gns.Services;
using NptLite.Shared.Dtos;

namespace NptLite.Gns.Controllers;

[ApiController]
[Route("api/npt")]
public class NptController : ControllerBase
{
    private readonly INptService _nptService;
    private readonly ILogger<NptController> _logger;

    public NptController(INptService nptService, ILogger<NptController> logger)
    {
        _nptService = nptService;
        _logger = logger;
    }

    [HttpGet("unanswered")]
    public async Task<IActionResult> GetUnanswered()
    {
        var list = await _nptService.GetUnansweredAsync();
        return Ok(list);
    }

    [HttpGet("{number}")]
    public async Task<IActionResult> GetByNumber(string number)
    {
        var dto = await _nptService.GetDetailAsync(number);
        if (dto == null) return NotFound();
        return Ok(dto);
    }

    [HttpPost("payment")]
    public async Task<IActionResult> ProcessPayment([FromBody] PaymentRequestDto dto)
    {
        try
        {
            var result = await _nptService.ApplyPaymentAsync(dto);
            return Ok(result);
        }
        catch (NptNotFoundException)
        {
            return NotFound();
        }
        catch (AlreadyPaidException)
        {
            return BadRequest(new PaymentResultDto(false, null, "НПТ уже исполнен"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при оплате {Number}", dto.NptNumber);
            return StatusCode(500, new PaymentResultDto(false, null, "Внутренняя ошибка"));
        }
    }
}
