using Microsoft.EntityFrameworkCore;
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
