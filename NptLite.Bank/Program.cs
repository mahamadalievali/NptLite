using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Repositories;
using NptLite.Bank.Services;
using NptLite.Bank.Telegram;
using NptLite.Bank.Workers;
using Polly;

// ============================================================
// СОЗДАНИЕ И НАСТРОЙКА ВЕБ-ПРИЛОЖЕНИЯ
// ============================================================

// Создаем строитель веб-приложения с предварительно настроенными сервисами
var builder = WebApplication.CreateBuilder(args);

// ============================================================
// 1. НАСТРОЙКА КОНТРОЛЛЕРОВ И JSON
// ============================================================

// Добавляем контроллеры с API-функциональностью
// Настраиваем сериализацию JSON: используем camelCase для имен свойств
// (например, "fullName" вместо "FullName")
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = 
        System.Text.Json.JsonNamingPolicy.CamelCase);

// ============================================================
// 2. НАСТРОЙКА SWAGGER (OPENAPI)
// ============================================================

// Добавляем Swagger для документирования API
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "NptLite Bank API", Version = "v1" });
});

// ============================================================
// 3. НАСТРОЙКА БАЗЫ ДАННЫХ
// ============================================================

// Регистрируем контекст базы данных с SQLite
// Строка подключения берется из appsettings.json
builder.Services.AddDbContext<BankDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("BankDb")));

// ============================================================
// 4. РЕГИСТРАЦИЯ РЕПОЗИТОРИЕВ (ДОСТУП К ДАННЫМ)
// ============================================================

// Scoped - создается новый экземпляр для каждого HTTP-запроса
builder.Services.AddScoped<INptBankRepository, NptBankRepository>();
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();

// ============================================================
// 5. РЕГИСТРАЦИЯ СЕРВИСОВ (БИЗНЕС-ЛОГИКА)
// ============================================================

// Scoped - для работы с HTTP-запросами
builder.Services.AddScoped<IPaymentService, PaymentService>();

// Singleton - один экземпляр на все приложение (комиссия не меняется)
builder.Services.AddSingleton<ICommissionCalculator, CommissionCalculator>();

// ============================================================
// 6. НАСТРОЙКА HTTP-КЛИЕНТА ДЛЯ ГНС API
// ============================================================

// Регистрируем HTTP-клиент с базовым адресом и таймаутом
builder.Services.AddHttpClient<IGnsApiClient, GnsApiClient>(client =>
{
    // Базовый URL для API ГНС (из конфигурации)
    client.BaseAddress = new Uri(builder.Configuration["GnsApi:BaseUrl"]!);
    
    // Таймаут запроса (по умолчанию 5 секунд)
    client.Timeout = TimeSpan.FromSeconds(
        builder.Configuration.GetValue<int>("GnsApi:TimeoutSeconds", 5)
    );
});

// ============================================================
// 7. РЕГИСТРАЦИЯ ФОНОВЫХ СЕРВИСОВ (WORKERS)
// ============================================================

// HostedService - фоновые задачи, работающие в течение всего времени жизни приложения
builder.Services.AddHostedService<IngestionWorker>();  // Воркер 1: загрузка данных из ГНС
builder.Services.AddHostedService<ProcessingWorker>(); // Воркер 2: обработка платежей

// ============================================================
// 8. РЕГИСТРАЦИЯ TELEGRAM СЕРВИСА
// ============================================================

// Singleton - один экземпляр для всех уведомлений
builder.Services.AddSingleton<IBankTelegramService, BankTelegramService>();

// ============================================================
// ПОСТРОЕНИЕ ПРИЛОЖЕНИЯ
// ============================================================

// Строим приложение из зарегистрированных сервисов
var app = builder.Build();

// ============================================================
// 9. ИНИЦИАЛИЗАЦИЯ БАЗЫ ДАННЫХ ПРИ ЗАПУСКЕ
// ============================================================

// Создаем отдельный scope для доступа к сервисам вне HTTP-запроса
using (var scope = app.Services.CreateScope())
{
    // Получаем контекст базы данных
    var db = scope.ServiceProvider.GetRequiredService<BankDbContext>();
    
    // Применяем миграции (создает таблицы, если их нет)
    db.Database.Migrate();
    
    // Заполняем БД тестовыми данными (клиенты, счета)
    await DbSeeder.SeedAsync(db);
}

// ============================================================
// 10. НАСТРОЙКА ПАЙПЛАЙНА ОБРАБОТКИ HTTP-ЗАПРОСОВ
// ============================================================

// Проверяем, запущено ли приложение в режиме разработки
if (app.Environment.IsDevelopment())
{
    // Включаем Swagger UI для удобного тестирования API
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Bank API v1"));
}

// ============================================================
// 11. НАСТРОЙКА МАРШРУТИЗАЦИИ
// ============================================================

// Маппим контроллеры на эндпоинты (например, /api/health, /api/clients и т.д.)
app.MapControllers();

// ============================================================
// 12. ЗАПУСК ПРИЛОЖЕНИЯ
// ============================================================

// Запускаем веб-сервер и начинаем обрабатывать запросы
app.Run();