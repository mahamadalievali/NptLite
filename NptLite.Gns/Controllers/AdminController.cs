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
        
        // Возвращаем DTO, а не модель, чтобы избежать циклических ссылок
        var response = new NptResponseDto(
            entity.Number,
            dto.Tin,              // берём из запроса
            dto.FullName,         // берём из запроса
            entity.DebtSum,
            entity.Status,
            entity.CreatedAt
        );
        
        return CreatedAtAction(nameof(NptController.GetByNumber), "Npt", new { number = entity.Number }, response);
    }

    [HttpGet("npt")]
    public async Task<IActionResult> GetAll()
    {
        var entities = await _nptService.GetAllAsync();
        
        // Преобразуем модели в DTO
        var response = entities.Select(e => new NptResponseDto(
            e.Number,
            e.Taxpayer?.Tin ?? string.Empty,
            e.Taxpayer?.FullName ?? string.Empty,
            e.DebtSum,
            e.Status,
            e.CreatedAt
        ));
        
        return Ok(response);
    }
}