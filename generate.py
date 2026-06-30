#!/usr/bin/env python3
"""
Скрипт для генерации файлов проекта NptLite.
Запускать из пустой папки (или папки, где будет располагаться проект).
"""

import os

# ----------------------------------------------------------------------
# Словарь: относительный путь -> содержимое файла
files = {}

# ============================== SHARED =================================
files["NptLite.Shared/NptLite.Shared.csproj"] = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
"""

files["NptLite.Shared/Dtos/NptResponseDto.cs"] = """namespace NptLite.Shared.Dtos;
public record NptResponseDto(string Number, string Tin, string FullName, decimal DebtSum, int Status, DateTime CreatedAt);
"""

files["NptLite.Shared/Dtos/NptDetailDto.cs"] = """namespace NptLite.Shared.Dtos;
public record NptDetailDto(string Number, string Tin, decimal DebtSum, decimal PaidSum, int Status);
"""

files["NptLite.Shared/Dtos/PaymentRequestDto.cs"] = """namespace NptLite.Shared.Dtos;
public record PaymentRequestDto(string NptNumber, decimal Sum);
"""

files["NptLite.Shared/Dtos/PaymentResultDto.cs"] = """namespace NptLite.Shared.Dtos;
public record PaymentResultDto(bool Success, int? NewStatus, string? Error);
"""

files["NptLite.Shared/Dtos/CreateNptRequestDto.cs"] = """namespace NptLite.Shared.Dtos;
public record CreateNptRequestDto(string Tin, string FullName, decimal DebtSum);
"""

files["NptLite.Shared/Dtos/GnsNptDto.cs"] = """namespace NptLite.Shared.Dtos;
public record GnsNptDto(string Number, string Tin, string FullName, decimal DebtSum, int Status, DateTime CreatedAt);
"""

files["NptLite.Shared/Dtos/GnsNptDetailDto.cs"] = """namespace NptLite.Shared.Dtos;
public record GnsNptDetailDto(string Number, string Tin, decimal DebtSum, decimal PaidSum, int Status);
"""

files["NptLite.Shared/Dtos/GnsPaymentResultDto.cs"] = """namespace NptLite.Shared.Dtos;
public record GnsPaymentResultDto(bool Success, int? NewStatus, string? Error);
"""

files["NptLite.Shared/Dtos/ReceiptDto.cs"] = """namespace NptLite.Shared.Dtos;
public record ReceiptDto(string NptNumber, string Tin, string ClientFullName, decimal DebtSum, decimal Commission, decimal TotalDebited, DateTime PaidAt);
"""

# ============================== GNS ====================================
files["NptLite.Gns/NptLite.Gns.csproj"] = """<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="8.0.8" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="8.0.8" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="6.7.3" />
    <PackageReference Include="Telegram.Bot" Version="20.0.0" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\\NptLite.Shared\\NptLite.Shared.csproj" />
  </ItemGroup>
</Project>
"""

files["NptLite.Gns/appsettings.json"] = """{
  "ConnectionStrings": {
    "GnsDb": "Data Source=gns.db"
  },
  "Telegram": {
    "GnsBotToken": "PLACEHOLDER",
    "GnsChatId": "0"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
"""

files["NptLite.Gns/appsettings.Development.json.example"] = """{
  "Telegram": {
    "GnsBotToken": "ВСТАВЬ_ТОКЕН_БОТА_ГНС",
    "GnsChatId": "ВСТАВЬ_CHAT_ID"
  }
}
"""

files["NptLite.Gns/Models/Taxpayer.cs"] = """namespace NptLite.Gns.Models;

public class Taxpayer
{
    public int Id { get; set; }
    public string Tin { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public ICollection<NptEntity> Npts { get; set; } = new List<NptEntity>();
}
"""

files["NptLite.Gns/Models/NptEntity.cs"] = """namespace NptLite.Gns.Models;

public class NptEntity
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int TaxpayerId { get; set; }
    public Taxpayer Taxpayer { get; set; } = null!;
    public decimal DebtSum { get; set; }
    public decimal PaidSum { get; set; } = 0m;
    public int Status { get; set; } = 2; // 2=Выставлено, 3=Исполнено, 4=Частично
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
"""

files["NptLite.Gns/Data/GnsDbContext.cs"] = """using Microsoft.EntityFrameworkCore;
using NptLite.Gns.Models;

namespace NptLite.Gns.Data;

public class GnsDbContext : DbContext
{
    public GnsDbContext(DbContextOptions<GnsDbContext> options) : base(options) { }

    public DbSet<Taxpayer> Taxpayers => Set<Taxpayer>();
    public DbSet<NptEntity> Npts => Set<NptEntity>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Taxpayer>(e =>
        {
            e.ToTable("Taxpayers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Tin).HasMaxLength(14).IsRequired();
            e.HasIndex(x => x.Tin).IsUnique();
            e.Property(x => x.FullName).HasMaxLength(255).IsRequired();
        });

        mb.Entity<NptEntity>(e =>
        {
            e.ToTable("Npts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Number).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.DebtSum).HasColumnType("decimal(15,2)");
            e.Property(x => x.PaidSum).HasColumnType("decimal(15,2)");
            e.HasOne(x => x.Taxpayer)
                .WithMany(x => x.Npts)
                .HasForeignKey(x => x.TaxpayerId);
        });
    }
}
"""

files["NptLite.Gns/Exceptions/NptNotFoundException.cs"] = """namespace NptLite.Gns.Exceptions;
public class NptNotFoundException : Exception
{
    public NptNotFoundException(string message) : base(message) { }
}
"""

files["NptLite.Gns/Exceptions/AlreadyPaidException.cs"] = """namespace NptLite.Gns.Exceptions;
public class AlreadyPaidException : Exception
{
    public AlreadyPaidException(string message) : base(message) { }
}
"""

files["NptLite.Gns/Repositories/INptRepository.cs"] = """using NptLite.Gns.Models;

namespace NptLite.Gns.Repositories;

public interface INptRepository
{
    Task<List<NptEntity>> GetByStatusesAsync(int[] statuses);
    Task<NptEntity?> FindByNumberAsync(string number);
    Task<NptEntity> AddAsync(NptEntity entity);
    Task UpdateAsync(NptEntity entity);
    Task<List<NptEntity>> GetAllAsync();
    Task<int> GetNextSequenceAsync();
}
"""

files["NptLite.Gns/Repositories/NptRepository.cs"] = """using Microsoft.EntityFrameworkCore;
using NptLite.Gns.Data;
using NptLite.Gns.Models;

namespace NptLite.Gns.Repositories;

public class NptRepository : INptRepository
{
    private readonly GnsDbContext _context;

    public NptRepository(GnsDbContext context)
    {
        _context = context;
    }

    public async Task<List<NptEntity>> GetByStatusesAsync(int[] statuses)
    {
        return await _context.Npts
            .Include(x => x.Taxpayer)
            .Where(x => statuses.Contains(x.Status))
            .ToListAsync();
    }

    public async Task<NptEntity?> FindByNumberAsync(string number)
    {
        return await _context.Npts
            .Include(x => x.Taxpayer)
            .FirstOrDefaultAsync(x => x.Number == number);
    }

    public async Task<NptEntity> AddAsync(NptEntity entity)
    {
        _context.Npts.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(NptEntity entity)
    {
        _context.Npts.Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<List<NptEntity>> GetAllAsync()
    {
        return await _context.Npts
            .Include(x => x.Taxpayer)
            .ToListAsync();
    }

    public async Task<int> GetNextSequenceAsync()
    {
        var count = await _context.Npts.CountAsync();
        return count + 1;
    }
}
"""

files["NptLite.Gns/Repositories/ITaxpayerRepository.cs"] = """using NptLite.Gns.Models;

namespace NptLite.Gns.Repositories;

public interface ITaxpayerRepository
{
    Task<Taxpayer?> FindByTinAsync(string tin);
    Task<Taxpayer> AddAsync(Taxpayer taxpayer);
}
"""

files["NptLite.Gns/Repositories/TaxpayerRepository.cs"] = """using Microsoft.EntityFrameworkCore;
using NptLite.Gns.Data;
using NptLite.Gns.Models;

namespace NptLite.Gns.Repositories;

public class TaxpayerRepository : ITaxpayerRepository
{
    private readonly GnsDbContext _context;

    public TaxpayerRepository(GnsDbContext context)
    {
        _context = context;
    }

    public async Task<Taxpayer?> FindByTinAsync(string tin)
    {
        return await _context.Taxpayers.FirstOrDefaultAsync(x => x.Tin == tin);
    }

    public async Task<Taxpayer> AddAsync(Taxpayer taxpayer)
    {
        _context.Taxpayers.Add(taxpayer);
        await _context.SaveChangesAsync();
        return taxpayer;
    }
}
"""

files["NptLite.Gns/Services/INptService.cs"] = """using NptLite.Gns.Models;
using NptLite.Shared.Dtos;

namespace NptLite.Gns.Services;

public interface INptService
{
    Task<List<NptResponseDto>> GetUnansweredAsync();
    Task<NptDetailDto?> GetDetailAsync(string number);
    Task<PaymentResultDto> ApplyPaymentAsync(PaymentRequestDto dto);
    Task<NptEntity> CreateAsync(CreateNptRequestDto dto);
    Task<List<NptEntity>> GetAllAsync();
}
"""

files["NptLite.Gns/Services/NptService.cs"] = """using NptLite.Gns.Exceptions;
using NptLite.Gns.Models;
using NptLite.Gns.Repositories;
using NptLite.Gns.Telegram;
using NptLite.Shared.Dtos;

namespace NptLite.Gns.Services;

public class NptService : INptService
{
    private readonly INptRepository _nptRepo;
    private readonly ITaxpayerRepository _taxpayerRepo;
    private readonly IGnsTelegramService _telegram;
    private readonly ILogger<NptService> _logger;

    public NptService(
        INptRepository nptRepo,
        ITaxpayerRepository taxpayerRepo,
        IGnsTelegramService telegram,
        ILogger<NptService> logger)
    {
        _nptRepo = nptRepo;
        _taxpayerRepo = taxpayerRepo;
        _telegram = telegram;
        _logger = logger;
    }

    public async Task<List<NptResponseDto>> GetUnansweredAsync()
    {
        var entities = await _nptRepo.GetByStatusesAsync(new[] { 2, 4 });
        return entities.Select(e => new NptResponseDto(
            e.Number,
            e.Taxpayer.Tin,
            e.Taxpayer.FullName,
            e.DebtSum,
            e.Status,
            e.CreatedAt
        )).ToList();
    }

    public async Task<NptDetailDto?> GetDetailAsync(string number)
    {
        var entity = await _nptRepo.FindByNumberAsync(number);
        if (entity == null) return null;

        _ = Task.Run(async () =>
        {
            try { await _telegram.SendNptAcceptedAsync(entity.Number, entity.Taxpayer.Tin, entity.DebtSum); }
            catch (Exception ex) { _logger.LogWarning(ex, "Ошибка отправки в Telegram"); }
        });

        return new NptDetailDto(
            entity.Number,
            entity.Taxpayer.Tin,
            entity.DebtSum,
            entity.PaidSum,
            entity.Status
        );
    }

    public async Task<PaymentResultDto> ApplyPaymentAsync(PaymentRequestDto dto)
    {
        var entity = await _nptRepo.FindByNumberAsync(dto.NptNumber)
            ?? throw new NptNotFoundException($"НПТ {dto.NptNumber} не найден");

        if (entity.Status == 3)
            throw new AlreadyPaidException($"НПТ {dto.NptNumber} уже исполнен");

        entity.PaidSum += dto.Sum;
        entity.Status = entity.PaidSum >= entity.DebtSum ? 3 : 4;

        await _nptRepo.UpdateAsync(entity);

        _ = Task.Run(async () =>
        {
            try { await _telegram.SendNptPaidAsync(entity.Number, dto.Sum, entity.Status); }
            catch (Exception ex) { _logger.LogWarning(ex, "Ошибка отправки в Telegram"); }
        });

        return new PaymentResultDto(true, entity.Status, null);
    }

    public async Task<NptEntity> CreateAsync(CreateNptRequestDto dto)
    {
        var taxpayer = await _taxpayerRepo.FindByTinAsync(dto.Tin);
        if (taxpayer == null)
        {
            taxpayer = await _taxpayerRepo.AddAsync(new Taxpayer
            {
                Tin = dto.Tin,
                FullName = dto.FullName
            });
        }

        int seq = await _nptRepo.GetNextSequenceAsync();
        string number = $"NPT-{DateTime.UtcNow.Year}-{seq:D6}";

        var entity = new NptEntity
        {
            Number = number,
            TaxpayerId = taxpayer.Id,
            DebtSum = dto.DebtSum,
            PaidSum = 0m,
            Status = 2,
            CreatedAt = DateTime.UtcNow
        };

        return await _nptRepo.AddAsync(entity);
    }

    public async Task<List<NptEntity>> GetAllAsync()
    {
        return await _nptRepo.GetAllAsync();
    }
}
"""

files["NptLite.Gns/Telegram/IGnsTelegramService.cs"] = """namespace NptLite.Gns.Telegram;

public interface IGnsTelegramService
{
    Task SendNptAcceptedAsync(string number, string tin, decimal debtSum);
    Task SendNptPaidAsync(string number, decimal sum, int newStatus);
    Task SendMessageAsync(string message);
}
"""

files["NptLite.Gns/Telegram/GnsTelegramService.cs"] = """using Telegram.Bot;

namespace NptLite.Gns.Telegram;

public class GnsTelegramService : IGnsTelegramService
{
    private readonly TelegramBotClient _botClient;
    private readonly long _chatId;
    private readonly ILogger<GnsTelegramService> _logger;
    private readonly bool _enabled;

    public GnsTelegramService(IConfiguration config, ILogger<GnsTelegramService> logger)
    {
        _logger = logger;
        var token = config["Telegram:GnsBotToken"];
        var chatIdStr = config["Telegram:GnsChatId"];

        _enabled = !string.IsNullOrEmpty(token) && token != "PLACEHOLDER"
                   && long.TryParse(chatIdStr, out long chatId) && chatId != 0;

        if (_enabled)
        {
            _chatId = long.Parse(chatIdStr!);
            _botClient = new TelegramBotClient(token!);
        }
        else
        {
            _logger.LogWarning("Telegram GNS бот не настроен — уведомления отключены");
            _botClient = null!;
        }
    }

    public async Task SendNptAcceptedAsync(string number, string tin, decimal debtSum)
    {
        await SendMessageAsync($"Принят к оплате: {number}, ИНН: {MaskTin(tin)}, сумма: {debtSum:F2} KGS");
    }

    public async Task SendNptPaidAsync(string number, decimal sum, int newStatus)
    {
        var statusText = newStatus == 3 ? "Исполнено" : "Частично";
        await SendMessageAsync($"Оплата: {number} — {sum:F2} KGS. Статус: {statusText}");
    }

    public async Task SendMessageAsync(string message)
    {
        if (!_enabled) { _logger.LogDebug("Telegram (GNS): {Message}", message); return; }
        try
        {
            await _botClient.SendTextMessageAsync(_chatId, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка Telegram GNS");
        }
    }

    private static string MaskTin(string tin)
    {
        if (tin.Length < 14) return tin;
        return tin[..6] + "******" + tin[^2..];
    }
}
"""

files["NptLite.Gns/Telegram/GnsBotPollingWorker.cs"] = """using System.Text;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using NptLite.Gns.Repositories;

namespace NptLite.Gns.Telegram;

public class GnsBotPollingWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<GnsBotPollingWorker> _logger;
    private TelegramBotClient? _botClient;
    private readonly bool _enabled;

    public GnsBotPollingWorker(IConfiguration config, IServiceProvider services, ILogger<GnsBotPollingWorker> logger)
    {
        _services = services;
        _logger = logger;
        var token = config["Telegram:GnsBotToken"];
        _enabled = !string.IsNullOrEmpty(token) && token != "PLACEHOLDER";
        if (_enabled) _botClient = new TelegramBotClient(token!);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled) { _logger.LogWarning("GnsBotPollingWorker отключён (токен не задан)"); return; }

        _botClient!.StartReceiving(OnUpdate, OnError,
            new ReceiverOptions { AllowedUpdates = new[] { UpdateType.Message } },
            stoppingToken);

        _logger.LogInformation("Бот ГНС: long polling запущен");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task OnUpdate(ITelegramBotClient client, Update update, CancellationToken ct)
    {
        if (update.Message?.Text is not { } text) return;
        var chatId = update.Message.Chat.Id;

        using var scope = _services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<INptRepository>();

        if (text.StartsWith("/stats"))
        {
            var all = await repo.GetAllAsync();
            var msg = $"Сводка:\nВсего: {all.Count}\nВыставлено: {all.Count(x => x.Status == 2)}\nИсполнено: {all.Count(x => x.Status == 3)}";
            await client.SendTextMessageAsync(chatId, msg, cancellationToken: ct);
        }
        else if (text.StartsWith("/pending"))
        {
            var pending = await repo.GetByStatusesAsync(new[] { 2, 4 });
            if (!pending.Any()) { await client.SendTextMessageAsync(chatId, "Нет pending НПТ", cancellationToken: ct); return; }
            var sb = new StringBuilder("Список pending:\n");
            foreach (var n in pending)
                sb.AppendLine($"{n.Number} | {n.Taxpayer.Tin} | {n.DebtSum:F2} KGS");
            await client.SendTextMessageAsync(chatId, sb.ToString(), cancellationToken: ct);
        }
    }

    private Task OnError(ITelegramBotClient client, Exception ex, CancellationToken ct)
    {
        _logger.LogError(ex, "Ошибка бота ГНС");
        return Task.CompletedTask;
    }
}
"""

files["NptLite.Gns/Controllers/NptController.cs"] = """using Microsoft.AspNetCore.Mvc;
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
"""

files["NptLite.Gns/Controllers/AdminController.cs"] = """using Microsoft.AspNetCore.Mvc;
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
"""

files["NptLite.Gns/Program.cs"] = """using Microsoft.EntityFrameworkCore;
using NptLite.Gns.Data;
using NptLite.Gns.Repositories;
using NptLite.Gns.Services;
using NptLite.Gns.Telegram;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "NptLite GNS API", Version = "v1" });
});

builder.Services.AddDbContext<GnsDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("GnsDb")));

builder.Services.AddScoped<INptRepository, NptRepository>();
builder.Services.AddScoped<ITaxpayerRepository, TaxpayerRepository>();
builder.Services.AddScoped<INptService, NptService>();
builder.Services.AddSingleton<IGnsTelegramService, GnsTelegramService>();
builder.Services.AddHostedService<GnsBotPollingWorker>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GnsDbContext>();
    db.Database.Migrate();
}

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "GNS API v1"));

app.MapControllers();
app.Run();
"""

# ============================== BANK ===================================
files["NptLite.Bank/NptLite.Bank.csproj"] = """<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="8.0.8" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="8.0.8" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="6.7.3" />
    <PackageReference Include="Telegram.Bot" Version="20.0.0" />
    <PackageReference Include="QRCoder" Version="1.4.3" />
    <PackageReference Include="Polly" Version="8.4.1" />
    <PackageReference Include="Microsoft.Extensions.Http.Polly" Version="8.0.8" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\\NptLite.Shared\\NptLite.Shared.csproj" />
  </ItemGroup>
</Project>
"""

files["NptLite.Bank/appsettings.json"] = """{
  "ConnectionStrings": {
    "BankDb": "Data Source=bank.db"
  },
  "GnsApi": {
    "BaseUrl": "http://localhost:5100",
    "TimeoutSeconds": 5
  },
  "Workers": {
    "IngestionIntervalSeconds": 30,
    "ProcessingIntervalSeconds": 10,
    "RetryConfirmationDelayMinutes": 1,
    "MaxConfirmationRetries": 3,
    "BatchSize": 20
  },
  "Telegram": {
    "BankBotToken": "PLACEHOLDER",
    "BankChatId": "0"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
"""

files["NptLite.Bank/appsettings.Development.json.example"] = """{
  "Telegram": {
    "BankBotToken": "ВСТАВЬ_ТОКЕН_БОТА_БАНКА",
    "BankChatId": "ВСТАВЬ_CHAT_ID"
  }
}
"""

files["NptLite.Bank/Models/Client.cs"] = """namespace NptLite.Bank.Models;

public class Client
{
    public int Id { get; set; }
    public string Tin { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public long? TelegramChatId { get; set; }
    public ICollection<Account> Accounts { get; set; } = new List<Account>();
}
"""

files["NptLite.Bank/Models/Account.cs"] = """namespace NptLite.Bank.Models;

public class Account
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public decimal Balance { get; set; }
    public bool IsBlocked { get; set; } = false;
    public ICollection<BankTransaction> Transactions { get; set; } = new List<BankTransaction>();
}
"""

files["NptLite.Bank/Models/NptBank.cs"] = """namespace NptLite.Bank.Models;

public class NptBank
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Tin { get; set; } = string.Empty;
    public decimal DebtSum { get; set; }
    public int GnsStatus { get; set; }
    public string InternalStatus { get; set; } = NptInternalStatus.New;
    public int RetryCount { get; set; } = 0;
    public DateTime? LastRetryAt { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<BankTransaction> BankTransactions { get; set; } = new List<BankTransaction>();
}
"""

files["NptLite.Bank/Models/NptInternalStatus.cs"] = """namespace NptLite.Bank.Models;

public static class NptInternalStatus
{
    public const string New                    = "New";
    public const string WaitingFunds           = "WaitingFunds";
    public const string Paid                   = "Paid";
    public const string ClosedExternally       = "ClosedExternally";
    public const string WaitingGnsConfirmation = "WaitingGnsConfirmation";
    public const string ErrorClientNotFound    = "ErrorClientNotFound";
    public const string ErrorAccountNotFound   = "ErrorAccountNotFound";
    public const string ErrorAccountBlocked    = "ErrorAccountBlocked";
}
"""

files["NptLite.Bank/Models/BankTransaction.cs"] = """namespace NptLite.Bank.Models;

public class BankTransaction
{
    public int Id { get; set; }
    public int NptBankId { get; set; }
    public NptBank NptBank { get; set; } = null!;
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public decimal Amount { get; set; }
    public string FromAccount { get; set; } = string.Empty;
    public string ToAccount { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsReversed { get; set; } = false;
}
"""

files["NptLite.Bank/Data/BankDbContext.cs"] = """using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Models;

namespace NptLite.Bank.Data;

public class BankDbContext : DbContext
{
    public BankDbContext(DbContextOptions<BankDbContext> options) : base(options) { }

    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<NptBank> NptBanks => Set<NptBank>();
    public DbSet<BankTransaction> BankTransactions => Set<BankTransaction>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Client>(e =>
        {
            e.ToTable("Clients");
            e.HasKey(x => x.Id);
            e.Property(x => x.Tin).HasMaxLength(14).IsRequired();
            e.HasIndex(x => x.Tin).IsUnique();
            e.Property(x => x.FullName).HasMaxLength(255).IsRequired();
        });

        mb.Entity<Account>(e =>
        {
            e.ToTable("Accounts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Balance).HasColumnType("decimal(15,2)");
            e.HasOne(x => x.Client).WithMany(x => x.Accounts).HasForeignKey(x => x.ClientId);
        });

        mb.Entity<NptBank>(e =>
        {
            e.ToTable("NptBanks");
            e.HasKey(x => x.Id);
            e.Property(x => x.Number).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.DebtSum).HasColumnType("decimal(15,2)");
            e.Property(x => x.InternalStatus).HasMaxLength(50).IsRequired();
        });

        mb.Entity<BankTransaction>(e =>
        {
            e.ToTable("BankTransactions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Amount).HasColumnType("decimal(15,2)");
            e.Property(x => x.FromAccount).HasMaxLength(50).IsRequired();
            e.Property(x => x.ToAccount).HasMaxLength(50).IsRequired();
            e.Property(x => x.Type).HasMaxLength(20).IsRequired();
            e.HasOne(x => x.NptBank).WithMany(x => x.BankTransactions).HasForeignKey(x => x.NptBankId);
            e.HasOne(x => x.Account).WithMany(x => x.Transactions).HasForeignKey(x => x.AccountId);
        });
    }
}
"""

files["NptLite.Bank/Repositories/INptBankRepository.cs"] = """using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

public interface INptBankRepository
{
    Task<NptBank?> FindByNumberAsync(string number);
    Task<NptBank> CreateAsync(NptBank npt);
    Task UpdateAsync(NptBank npt);
    Task<List<NptBank>> GetPendingAsync(int batchSize);
    Task<List<NptBank>> GetWaitingConfirmationAsync();
}
"""

files["NptLite.Bank/Repositories/NptBankRepository.cs"] = """using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

public class NptBankRepository : INptBankRepository
{
    private readonly BankDbContext _context;

    public NptBankRepository(BankDbContext context) => _context = context;

    public async Task<NptBank?> FindByNumberAsync(string number) =>
        await _context.NptBanks.FirstOrDefaultAsync(x => x.Number == number);

    public async Task<NptBank> CreateAsync(NptBank npt)
    {
        _context.NptBanks.Add(npt);
        await _context.SaveChangesAsync();
        return npt;
    }

    public async Task UpdateAsync(NptBank npt)
    {
        npt.UpdatedAt = DateTime.UtcNow;
        _context.NptBanks.Update(npt);
        await _context.SaveChangesAsync();
    }

    public async Task<List<NptBank>> GetPendingAsync(int batchSize) =>
        await _context.NptBanks
            .Where(x => x.InternalStatus == NptInternalStatus.New ||
                        x.InternalStatus == NptInternalStatus.WaitingFunds)
            .OrderBy(x => x.UpdatedAt)
            .Take(batchSize)
            .ToListAsync();

    public async Task<List<NptBank>> GetWaitingConfirmationAsync() =>
        await _context.NptBanks
            .Where(x => x.InternalStatus == NptInternalStatus.WaitingGnsConfirmation && x.RetryCount < 3)
            .ToListAsync();
}
"""

files["NptLite.Bank/Repositories/IClientRepository.cs"] = """using NptLite.Bank.Models;
namespace NptLite.Bank.Repositories;
public interface IClientRepository
{
    Task<Client?> FindByTinAsync(string tin);
    Task AddAsync(Client client);
}
"""

files["NptLite.Bank/Repositories/ClientRepository.cs"] = """using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

public class ClientRepository : IClientRepository
{
    private readonly BankDbContext _context;
    public ClientRepository(BankDbContext context) => _context = context;

    public async Task<Client?> FindByTinAsync(string tin) =>
        await _context.Clients.Include(c => c.Accounts).FirstOrDefaultAsync(c => c.Tin == tin);

    public async Task AddAsync(Client client)
    {
        _context.Clients.Add(client);
        await _context.SaveChangesAsync();
    }
}
"""

files["NptLite.Bank/Repositories/IAccountRepository.cs"] = """using NptLite.Bank.Models;
namespace NptLite.Bank.Repositories;
public interface IAccountRepository
{
    Task<Account?> GetFirstByClientIdAsync(int clientId);
    Task UpdateAsync(Account account);
}
"""

files["NptLite.Bank/Repositories/AccountRepository.cs"] = """using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

public class AccountRepository : IAccountRepository
{
    private readonly BankDbContext _context;
    public AccountRepository(BankDbContext context) => _context = context;

    public async Task<Account?> GetFirstByClientIdAsync(int clientId) =>
        await _context.Accounts.FirstOrDefaultAsync(a => a.ClientId == clientId);

    public async Task UpdateAsync(Account account)
    {
        _context.Accounts.Update(account);
        await _context.SaveChangesAsync();
    }
}
"""

files["NptLite.Bank/Repositories/ITransactionRepository.cs"] = """using NptLite.Bank.Models;
namespace NptLite.Bank.Repositories;
public interface ITransactionRepository
{
    Task AddRangeAsync(IEnumerable<BankTransaction> transactions);
    Task MarkReversedByNptBankIdAsync(int nptBankId);
}
"""

files["NptLite.Bank/Repositories/TransactionRepository.cs"] = """using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly BankDbContext _context;
    public TransactionRepository(BankDbContext context) => _context = context;

    public async Task AddRangeAsync(IEnumerable<BankTransaction> transactions)
    {
        await _context.BankTransactions.AddRangeAsync(transactions);
        await _context.SaveChangesAsync();
    }

    public async Task MarkReversedByNptBankIdAsync(int nptBankId)
    {
        var txs = await _context.BankTransactions.Where(t => t.NptBankId == nptBankId).ToListAsync();
        foreach (var t in txs) t.IsReversed = true;
        await _context.SaveChangesAsync();
    }
}
"""

files["NptLite.Bank/Services/ICommissionCalculator.cs"] = """namespace NptLite.Bank.Services;
public interface ICommissionCalculator
{
    decimal Calculate(decimal amount);
}
"""

files["NptLite.Bank/Services/CommissionCalculator.cs"] = """namespace NptLite.Bank.Services;

public class CommissionCalculator : ICommissionCalculator
{
    public decimal Calculate(decimal amount) => amount switch
    {
        <= 0m       => 0m,
        <= 20000m   => 10m,
        <= 100000m  => 35m,
        <= 500000m  => 50m,
        <= 1000000m => 70m,
        _           => 150m
    };
}
"""

files["NptLite.Bank/Services/IGnsApiClient.cs"] = """using NptLite.Shared.Dtos;
namespace NptLite.Bank.Services;
public interface IGnsApiClient
{
    Task<List<GnsNptDto>> GetUnansweredAsync();
    Task<GnsNptDetailDto?> GetNptDetailAsync(string number);
    Task<GnsPaymentResultDto?> SendPaymentAsync(string nptNumber, decimal sum);
}
"""

files["NptLite.Bank/Services/GnsApiClient.cs"] = """using System.Net.Http.Json;
using NptLite.Shared.Dtos;

namespace NptLite.Bank.Services;

public class GnsApiClient : IGnsApiClient
{
    private readonly HttpClient _http;
    private readonly ILogger<GnsApiClient> _logger;

    public GnsApiClient(HttpClient http, ILogger<GnsApiClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<List<GnsNptDto>> GetUnansweredAsync()
    {
        var response = await _http.GetAsync("api/npt/unanswered");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<GnsNptDto>>() ?? new();
    }

    public async Task<GnsNptDetailDto?> GetNptDetailAsync(string number)
    {
        try
        {
            var response = await _http.GetAsync($"api/npt/{number}");
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<GnsNptDetailDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GET /api/npt/{Number} failed", number);
            throw;
        }
    }

    public async Task<GnsPaymentResultDto?> SendPaymentAsync(string nptNumber, decimal sum)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/npt/payment", new PaymentRequestDto(nptNumber, sum));
            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<GnsPaymentResultDto>();
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                return await response.Content.ReadFromJsonAsync<GnsPaymentResultDto>();

            _logger.LogError("POST /payment: {Code}", response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "POST /payment failed for {Number}", nptNumber);
            return null;
        }
    }
}
"""

files["NptLite.Bank/Services/IPaymentService.cs"] = """using NptLite.Bank.Models;
namespace NptLite.Bank.Services;
public interface IPaymentService
{
    Task ProcessNptAsync(NptBank npt);
    Task RetryConfirmationAsync(NptBank npt);
}
"""

files["NptLite.Bank/Services/PaymentService.cs"] = """using NptLite.Bank.Data;
using NptLite.Bank.Models;
using NptLite.Bank.Repositories;
using NptLite.Bank.Telegram;
using NptLite.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace NptLite.Bank.Services;

public class PaymentService : IPaymentService
{
    private readonly BankDbContext _db;
    private readonly IClientRepository _clientRepo;
    private readonly IAccountRepository _accountRepo;
    private readonly ITransactionRepository _txRepo;
    private readonly INptBankRepository _nptRepo;
    private readonly IGnsApiClient _gnsApi;
    private readonly ICommissionCalculator _commission;
    private readonly IBankTelegramService _telegram;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        BankDbContext db, IClientRepository clientRepo, IAccountRepository accountRepo,
        ITransactionRepository txRepo, INptBankRepository nptRepo, IGnsApiClient gnsApi,
        ICommissionCalculator commission, IBankTelegramService telegram, ILogger<PaymentService> logger)
    {
        _db = db; _clientRepo = clientRepo; _accountRepo = accountRepo;
        _txRepo = txRepo; _nptRepo = nptRepo; _gnsApi = gnsApi;
        _commission = commission; _telegram = telegram; _logger = logger;
    }

    public async Task ProcessNptAsync(NptBank npt)
    {
        // Шаг 1 — клиент
        var client = await _clientRepo.FindByTinAsync(npt.Tin);
        if (client == null)
        {
            npt.InternalStatus = NptInternalStatus.ErrorClientNotFound;
            await _nptRepo.UpdateAsync(npt);
            _logger.LogWarning("Клиент ИНН {Tin} не найден — НПТ {Num}", npt.Tin, npt.Number);
            return;
        }

        // Шаг 2 — счёт
        var account = await _accountRepo.GetFirstByClientIdAsync(client.Id);
        if (account == null)
        {
            npt.InternalStatus = NptInternalStatus.ErrorAccountNotFound;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // Шаг 3 — блокировка
        if (account.IsBlocked)
        {
            npt.InternalStatus = NptInternalStatus.ErrorAccountBlocked;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // Шаг 4 — актуальный статус в ГНС
        GnsNptDetailDto? detail;
        try { detail = await _gnsApi.GetNptDetailAsync(npt.Number); }
        catch { _logger.LogWarning("ГНС недоступна для {Num}, пропускаем", npt.Number); return; }

        if (detail == null || detail.Status == 3)
        {
            npt.InternalStatus = NptInternalStatus.ClosedExternally;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // Шаг 5 — остаток
        decimal remain = detail.DebtSum - detail.PaidSum;
        if (remain <= 0)
        {
            npt.InternalStatus = NptInternalStatus.ClosedExternally;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // Шаг 6 — комиссия и баланс
        decimal fee = _commission.Calculate(remain);
        if (account.Balance < remain + fee)
        {
            npt.InternalStatus = NptInternalStatus.WaitingFunds;
            await _nptRepo.UpdateAsync(npt);
            _logger.LogInformation("НПТ {Num}: баланс {Bal} < нужно {Need}", npt.Number, account.Balance, remain + fee);
            return;
        }

        // Шаг 7 — атомарное списание
        await using var dbTx = await _db.Database.BeginTransactionAsync();
        try
        {
            account.Balance -= remain + fee;
            _db.Accounts.Update(account);
            await _db.BankTransactions.AddRangeAsync(
                new BankTransaction { NptBankId = npt.Id, AccountId = account.Id, Amount = fee,    FromAccount = account.Id.ToString(), ToAccount = "TRANSIT", Type = "Commission",  CreatedAt = DateTime.UtcNow },
                new BankTransaction { NptBankId = npt.Id, AccountId = account.Id, Amount = remain, FromAccount = account.Id.ToString(), ToAccount = "GNS",     Type = "TaxPayment", CreatedAt = DateTime.UtcNow }
            );
            await _db.SaveChangesAsync();
            await dbTx.CommitAsync();
        }
        catch (Exception ex)
        {
            await dbTx.RollbackAsync();
            _logger.LogError(ex, "Ошибка списания для {Num}", npt.Number);
            throw;
        }

        // Шаг 8 — подтверждение в ГНС
        var result = await _gnsApi.SendPaymentAsync(npt.Number, remain);

        if (result == null)
        {
            npt.InternalStatus = NptInternalStatus.WaitingGnsConfirmation;
            npt.RetryCount = 0;
            npt.LastRetryAt = null;
            await _nptRepo.UpdateAsync(npt);
            _logger.LogWarning("ГНС не ответила для {Num} — WaitingGnsConfirmation", npt.Number);
            return;
        }

        if (result.Success)
        {
            npt.InternalStatus = NptInternalStatus.Paid;
            await _nptRepo.UpdateAsync(npt);
            await _telegram.SendReceiptAsync(new ReceiptDto(npt.Number, client.Tin, client.FullName, remain, fee, remain + fee, DateTime.UtcNow));
            _logger.LogInformation("НПТ {Num} ОПЛАЧЕН", npt.Number);
        }
        else
        {
            _logger.LogWarning("ГНС отвергла платёж {Num}: {Err}", npt.Number, result.Error);
            await using var compTx = await _db.Database.BeginTransactionAsync();
            try
            {
                account.Balance += remain + fee;
                _db.Accounts.Update(account);
                await _txRepo.MarkReversedByNptBankIdAsync(npt.Id);
                npt.InternalStatus = NptInternalStatus.ClosedExternally;
                await _nptRepo.UpdateAsync(npt);
                await _db.SaveChangesAsync();
                await compTx.CommitAsync();
            }
            catch (Exception ex)
            {
                await compTx.RollbackAsync();
                _logger.LogError(ex, "Ошибка компенсации для {Num}", npt.Number);
            }
        }
    }

    public async Task RetryConfirmationAsync(NptBank npt)
    {
        if (npt.RetryCount >= 3) { _logger.LogError("Исчерпаны ретраи для {Num}", npt.Number); return; }

        npt.RetryCount++;
        npt.LastRetryAt = DateTime.UtcNow;
        await _nptRepo.UpdateAsync(npt);

        GnsNptDetailDto? detail;
        try { detail = await _gnsApi.GetNptDetailAsync(npt.Number); }
        catch { return; }

        if (detail == null || detail.Status == 3 || detail.DebtSum - detail.PaidSum <= 0)
        {
            npt.InternalStatus = NptInternalStatus.ClosedExternally;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        decimal remain = detail.DebtSum - detail.PaidSum;
        var result = await _gnsApi.SendPaymentAsync(npt.Number, remain);
        if (result == null) return;

        if (result.Success)
        {
            npt.InternalStatus = NptInternalStatus.Paid;
            await _nptRepo.UpdateAsync(npt);
            var client = await _clientRepo.FindByTinAsync(npt.Tin);
            decimal fee = _commission.Calculate(remain);
            await _telegram.SendReceiptAsync(new ReceiptDto(
                npt.Number, client?.Tin ?? npt.Tin, client?.FullName ?? "-", remain, fee, remain + fee, DateTime.UtcNow));
        }
    }
}
"""

files["NptLite.Bank/Workers/IngestionWorker.cs"] = """using NptLite.Bank.Models;
using NptLite.Bank.Repositories;
using NptLite.Bank.Services;

namespace NptLite.Bank.Workers;

public class IngestionWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<IngestionWorker> _logger;
    private readonly int _intervalSec;

    public IngestionWorker(IServiceProvider services, IConfiguration config, ILogger<IngestionWorker> logger)
    {
        _services = services;
        _logger = logger;
        _intervalSec = config.GetValue<int>("Workers:IngestionIntervalSeconds", 30);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("IngestionWorker запущен (интервал {Sec}с)", _intervalSec);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(_intervalSec), stoppingToken);

            try
            {
                using var scope = _services.CreateScope();
                var gnsApi = scope.ServiceProvider.GetRequiredService<IGnsApiClient>();
                var repo   = scope.ServiceProvider.GetRequiredService<INptBankRepository>();

                var list = await gnsApi.GetUnansweredAsync();
                _logger.LogInformation("IngestionWorker: получено {Count} НПТ от ГНС", list.Count);

                foreach (var dto in list)
                {
                    var existing = await repo.FindByNumberAsync(dto.Number);
                    if (existing == null)
                    {
                        await repo.CreateAsync(new NptBank
                        {
                            Number = dto.Number,
                            Tin = dto.Tin,
                            DebtSum = dto.DebtSum,
                            GnsStatus = dto.Status,
                            InternalStatus = NptInternalStatus.New,
                            UpdatedAt = DateTime.UtcNow
                        });
                        _logger.LogDebug("Добавлен НПТ {Num}", dto.Number);
                    }
                    else
                    {
                        existing.DebtSum   = dto.DebtSum;
                        existing.GnsStatus = dto.Status;
                        await repo.UpdateAsync(existing);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "IngestionWorker: ГНС недоступна");
            }
        }
    }
}
"""

files["NptLite.Bank/Workers/ProcessingWorker.cs"] = """using NptLite.Bank.Repositories;
using NptLite.Bank.Services;
using NptLite.Bank.Telegram;

namespace NptLite.Bank.Workers;

public class ProcessingWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<ProcessingWorker> _logger;
    private readonly int _intervalSec;
    private readonly int _batchSize;
    private readonly int _retryDelayMin;

    public ProcessingWorker(IServiceProvider services, IConfiguration config, ILogger<ProcessingWorker> logger)
    {
        _services = services;
        _logger = logger;
        _intervalSec   = config.GetValue<int>("Workers:ProcessingIntervalSeconds", 10);
        _batchSize      = config.GetValue<int>("Workers:BatchSize", 20);
        _retryDelayMin  = config.GetValue<int>("Workers:RetryConfirmationDelayMinutes", 1);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ProcessingWorker запущен (интервал {Sec}с)", _intervalSec);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(_intervalSec), stoppingToken);

            try
            {
                using var scope    = _services.CreateScope();
                var repo           = scope.ServiceProvider.GetRequiredService<INptBankRepository>();
                var paymentService = scope.ServiceProvider.GetRequiredService<IPaymentService>();
                var telegram       = scope.ServiceProvider.GetRequiredService<IBankTelegramService>();

                // Основная очередь: New | WaitingFunds
                var batch = await repo.GetPendingAsync(_batchSize);
                if (batch.Count > 0)
                    _logger.LogInformation("ProcessingWorker: обрабатываем {Count} НПТ", batch.Count);

                foreach (var npt in batch)
                {
                    try { await paymentService.ProcessNptAsync(npt); }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка обработки НПТ {Num}", npt.Number);
                        await telegram.SendErrorAsync($"Ошибка обработки {npt.Number}: {ex.Message}");
                    }
                }

                // Повторные подтверждения: WaitingGnsConfirmation
                var waiting = await repo.GetWaitingConfirmationAsync();
                foreach (var npt in waiting)
                {
                    if (npt.LastRetryAt.HasValue &&
                        (DateTime.UtcNow - npt.LastRetryAt.Value).TotalMinutes < _retryDelayMin)
                        continue;

                    try { await paymentService.RetryConfirmationAsync(npt); }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка ретрая для {Num}", npt.Number);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Критическая ошибка ProcessingWorker");
            }
        }
    }
}
"""

files["NptLite.Bank/Telegram/IBankTelegramService.cs"] = """using NptLite.Shared.Dtos;
namespace NptLite.Bank.Telegram;
public interface IBankTelegramService
{
    Task SendReceiptAsync(ReceiptDto receipt);
    Task SendErrorAsync(string message);
}
"""

files["NptLite.Bank/Telegram/BankTelegramService.cs"] = """using System.Text;
using QRCoder;
using Telegram.Bot;
using Telegram.Bot.Types.InputFiles;
using NptLite.Shared.Dtos;

namespace NptLite.Bank.Telegram;

public class BankTelegramService : IBankTelegramService
{
    private readonly TelegramBotClient? _bot;
    private readonly long _chatId;
    private readonly bool _enabled;
    private readonly ILogger<BankTelegramService> _logger;

    public BankTelegramService(IConfiguration config, ILogger<BankTelegramService> logger)
    {
        _logger = logger;
        var token = config["Telegram:BankBotToken"];
        var chatIdStr = config["Telegram:BankChatId"];
        _enabled = !string.IsNullOrEmpty(token) && token != "PLACEHOLDER"
                   && long.TryParse(chatIdStr, out long chatId) && chatId != 0;
        if (_enabled)
        {
            _chatId = long.Parse(chatIdStr!);
            _bot = new TelegramBotClient(token!);
        }
        else _logger.LogWarning("Telegram Bank бот не настроен — чеки отключены");
    }

    public async Task SendReceiptAsync(ReceiptDto r)
    {
        var text = new StringBuilder()
            .AppendLine("✅ ОПЛАЧЕНО")
            .AppendLine($"НПТ: {r.NptNumber}")
            .AppendLine($"Клиент: {r.ClientFullName}")
            .AppendLine($"ИНН: {MaskTin(r.Tin)}")
            .AppendLine($"Долг: {r.DebtSum:F2} KGS")
            .AppendLine($"Комиссия: {r.Commission:F2} KGS")
            .AppendLine($"Итого: {r.TotalDebited:F2} KGS")
            .AppendLine($"Дата: {r.PaidAt:yyyy-MM-dd HH:mm:ss} UTC")
            .ToString();

        if (!_enabled) { _logger.LogInformation("Чек (без Telegram):\n{Text}", text); return; }

        try
        {
            var qrData = $"{{\"npt\":\"{r.NptNumber}\",\"tin\":\"{r.Tin}\",\"sum\":{r.DebtSum},\"date\":\"{r.PaidAt:O}\"}}";
            using var qrStream = GenerateQrPng(qrData);
            await _bot!.SendPhotoAsync(_chatId, new InputOnlineFile(qrStream, "receipt.png"), caption: text);
        }
        catch (Exception ex) { _logger.LogError(ex, "Ошибка отправки чека в Telegram"); }
    }

    public async Task SendErrorAsync(string message)
    {
        if (!_enabled) { _logger.LogWarning("Ошибка банка: {Msg}", message); return; }
        try { await _bot!.SendTextMessageAsync(_chatId, $"❌ {message}"); }
        catch (Exception ex) { _logger.LogError(ex, "Ошибка SendError в Telegram"); }
    }

    private static string MaskTin(string tin) =>
        tin.Length < 14 ? tin : tin[..6] + "******" + tin[^2..];

    private static MemoryStream GenerateQrPng(string text)
    {
        using var gen = new QRCodeGenerator();
        var data = gen.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        var qr = new PngByteQRCode(data);
        var bytes = qr.GetGraphic(10);
        return new MemoryStream(bytes);
    }
}
"""

files["NptLite.Bank/Controllers/HealthController.cs"] = """using Microsoft.AspNetCore.Mvc;
using NptLite.Bank.Data;
using NptLite.Bank.Models;
using NptLite.Bank.Repositories;

namespace NptLite.Bank.Controllers;

[ApiController]
[Route("api")]
public class HealthController : ControllerBase
{
    private readonly BankDbContext _db;
    private readonly IClientRepository _clientRepo;

    public HealthController(BankDbContext db, IClientRepository clientRepo)
    {
        _db = db;
        _clientRepo = clientRepo;
    }

    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "healthy", timestamp = DateTime.UtcNow });

    [HttpPost("seed")]
    public async Task<IActionResult> Seed()
    {
        var testClients = new[]
        {
            new { Tin = "12345678901234", FullName = "ОсОО Ромашка",     Balance = 50000m },
            new { Tin = "98765432109876", FullName = "ИП Иванов Иван",   Balance = 5000m  },
            new { Tin = "11111111111111", FullName = "ОАО Бедный клиент", Balance = 100m   },
        };

        var created = new List<string>();
        foreach (var c in testClients)
        {
            if (await _clientRepo.FindByTinAsync(c.Tin) != null) continue;
            var client = new Client { Tin = c.Tin, FullName = c.FullName };
            await _clientRepo.AddAsync(client);
            _db.Accounts.Add(new Account { ClientId = client.Id, Balance = c.Balance });
            await _db.SaveChangesAsync();
            created.Add(c.FullName);
        }

        if (created.Count == 0) return Ok(new { message = "Клиенты уже существуют" });
        return Ok(new { message = "Созданы клиенты", clients = created });
    }
}
"""

files["NptLite.Bank/Program.cs"] = """using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Repositories;
using NptLite.Bank.Services;
using NptLite.Bank.Telegram;
using NptLite.Bank.Workers;
using Polly;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "NptLite Bank API", Version = "v1" });
});

builder.Services.AddDbContext<BankDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("BankDb")));

builder.Services.AddScoped<INptBankRepository, NptBankRepository>();
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();

builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddSingleton<ICommissionCalculator, CommissionCalculator>();

builder.Services.AddHttpClient<IGnsApiClient, GnsApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["GnsApi:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("GnsApi:TimeoutSeconds", 5));
})
.AddTransientHttpErrorPolicy(p => p.WaitAndRetryAsync(3, _ => TimeSpan.FromSeconds(5)));

builder.Services.AddHostedService<IngestionWorker>();
builder.Services.AddHostedService<ProcessingWorker>();
builder.Services.AddSingleton<IBankTelegramService, BankTelegramService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BankDbContext>();
    db.Database.Migrate();
}

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Bank API v1"));

app.MapControllers();
app.Run();
"""

# ----------------------------------------------------------------------
# Запись всех файлов
print("Создаю структуру проекта...")
for path, content in files.items():
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'w', encoding='utf-8') as f:
        f.write(content)
    print(f"  {path}")

print(f"\n✅ Готово! Сгенерировано {len(files)} файлов.")
