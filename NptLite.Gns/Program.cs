using Microsoft.EntityFrameworkCore;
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
