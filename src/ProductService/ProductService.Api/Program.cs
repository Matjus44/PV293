using MassTransit;
using Microsoft.EntityFrameworkCore;
using ProductService.Api.Application;
using ProductService.Api.Application.Abstractions;
using ProductService.Api.Infrastructure;
using ProductService.Api.Infrastructure.Messaging;
using ProductService.Api.Infrastructure.Repositories;
using ProductService.Api.Infrastructure.UnitOfWork;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.CustomSchemaIds(type => type.FullName);
});

builder.Services.AddDbContext<ProductDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("Database"),
        npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "public")
    ));

// MassTransit
builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();


    // x.AddConsumers(typeof(Program).Assembly);
    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitConfig = builder.Configuration.GetSection("RabbitMQ");
        var host = rabbitConfig["Host"] ?? "localhost";
        var port = ushort.TryParse(rabbitConfig["Port"], out var p) ? p : (ushort)5672;

        cfg.Host(host, port, "/", h =>
        {
            h.Username(rabbitConfig["Username"] ?? "guest");
            h.Password(rabbitConfig["Password"] ?? "guest");
        });

        // cfg.ConfigureEndpoints(context);
    });
});

// Infra impl
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<IEventBus, MassTransitEventBus>();

// Register Handlers
builder.Services.AddApplication();

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Database")!);

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapHealthChecks("/health");
app.MapControllers();
app.MapGet("/", () => "Product Service is running").ExcludeFromDescription();

app.Run();

namespace ProductService.Api
{
    public partial class Program { }
}