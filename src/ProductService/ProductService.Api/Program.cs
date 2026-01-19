using MassTransit;
using Microsoft.EntityFrameworkCore;
using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Handlers.Parameters;
using ProductService.Api.Application.Handlers.Products;
using ProductService.Api.Application.Handlers.Rules;
using ProductService.Api.Infrastructure;
using ProductService.Api.Infrastructure.Messaging;
using ProductService.Api.Infrastructure.Repositories;
using ProductService.Api.Infrastructure.UnitOfWork;

var builder = WebApplication.CreateBuilder(args);

// Controllers + Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// DbContext
builder.Services.AddDbContext<ProductDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

// MassTransit (RabbitMQ)
builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitConfig = builder.Configuration.GetSection("RabbitMQ");

        cfg.Host(rabbitConfig["Host"], "/", h =>
        {
            h.Username(rabbitConfig["Username"] ?? "guest");
            h.Password(rabbitConfig["Password"] ?? "guest");
        });
        
        // cfg.ConfigureEndpoints(context);
    });
});

// Application abstractions -> Infrastructure implementations
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<IEventBus, MassTransitEventBus>();

// Handlers
builder.Services.AddScoped<CreateProductCommandHandler>();
builder.Services.AddScoped<UpdateProductCommandHandler>();
builder.Services.AddScoped<DeleteProductCommandHandler>();
builder.Services.AddScoped<AddParameterCommandHandler>();
builder.Services.AddScoped<UpdateQualityRuleCommandHandler>();

builder.Services.AddDbContext<ProductDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("Database"),
        npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "public")
    ));

// Health checks
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Database")!);

var app = builder.Build();

// Swagger
app.UseSwagger();
app.UseSwaggerUI();

app.MapHealthChecks("/health");
app.MapControllers();
app.MapGet("/", () => "Product Service is running");

app.Run();
