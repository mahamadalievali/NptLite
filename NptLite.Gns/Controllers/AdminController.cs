using Microsoft.AspNetCore.Mvc;
using NptLite.Gns.Services;
using NptLite.Shared.Dtos;

namespace NptLite.Gns.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly INptService _nptService;

    public AdminController(INptService nptService)
    {
        _nptService = nptService;
    }

    [HttpPost("npt")]
    public async Task<IActionResult> CreateNpt([FromBody] CreateNptRequestDto dto)
    {
        if (dto.DebtSum <= 0 || string.IsNullOrWhiteSpace(dto.Tin) || dto.Tin.Length != 14)
            return BadRequest("Неверные данные: DebtSum > 0, Tin = 14 символов");

        var entity = await _nptService.CreateAsync(dto);
        return CreatedAtAction(nameof(NptController.GetByNumber), "Npt", new { number = entity.Number }, entity);
    }

    [HttpGet("npt")]
    public async Task<IActionResult> GetAll()
    {
        var all = await _nptService.GetAllAsync();
        return Ok(all);
    }
}
