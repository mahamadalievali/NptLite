using Microsoft.EntityFrameworkCore;
using NptLite.Gns.Data;
using NptLite.Gns.Repositories;
using NptLite.Gns.Services;
using NptLite.Gns.Telegram;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Controllers + JSON config
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;

        // важно: защита от циклов (Taxpayer <-> Npt)
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;

        o.JsonSerializerOptions.MaxDepth = 64;
    });

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "NptLite GNS API", Version = "v1" });
});

// Database
builder.Services.AddDbContext<GnsDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("GnsDb")));

// Repositories
builder.Services.AddScoped<INptRepository, NptRepository>();
builder.Services.AddScoped<ITaxpayerRepository, TaxpayerRepository>();

// Services
builder.Services.AddScoped<INptService, NptService>();
builder.Services.AddSingleton<IGnsTelegramService, GnsTelegramService>();
builder.Services.AddHostedService<GnsBotPollingWorker>();

var app = builder.Build();

// DB migrate
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GnsDbContext>();
    db.Database.Migrate();
}

// Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "GNS API v1"));
}

app.MapControllers();
app.Run();