using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using EquipmentService.Api.Infrastructure.Services;
using EquipmentService.Api.Features.Calibration;
using EquipmentService.Api.Features.Consumers;
using EquipmentService.Api.Features.Equipment;
using EquipmentService.Api.Features.Inspection;
using EquipmentService.Api.Features.Maintenance;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// database
builder.Services.AddDbContext<EquipmentDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("Database"),
        npgsqlOptions =>
        {
            npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "equipment");
        });
});

// MassTransit + RabbitMQ
builder.Services.AddMassTransit(x =>
{
    // auto-discover all consumers in the assembly
    x.AddConsumers(typeof(Program).Assembly);

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitMqConfig = builder.Configuration.GetSection("RabbitMQ");
        var host = rabbitMqConfig["Host"] ?? "localhost";
        var port = ushort.TryParse(rabbitMqConfig["Port"], out var p) ? p : (ushort)5672;

        cfg.Host(host, port, "/", h =>
        {
            h.Username(rabbitMqConfig["Username"] ?? "guest");
            h.Password(rabbitMqConfig["Password"] ?? "guest");
        });
        
        // configure endpoint for EquipmentAvailabilityPolicy
        cfg.ReceiveEndpoint("equipment-availability-policy", e =>
        {
            e.ConfigureConsumer<EquipmentAvailabilityPolicy>(context);
        });
        
        // configure endpoint for ResolutionPolicy
        cfg.ReceiveEndpoint("equipment-resolution-policy", e =>
        {
            e.ConfigureConsumer<ResolutionPolicy>(context);
        });
        
        // configure endpoint for CalibrationExpiryPolicy
        cfg.ReceiveEndpoint("equipment-calibration-expiry-policy", e =>
        {
            e.ConfigureConsumer<CalibrationExpiryPolicy>(context);
        });

        // configure endpoint for ConsecutiveFailurePolicy
        cfg.ReceiveEndpoint("equipment-consecutive-failure-policy", e =>
        {
            e.ConfigureConsumer<ConsecutiveFailurePolicy>(context);
        });
        
        cfg.ConfigureEndpoints(context);
    });
});

// health checks
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Database")!);

// background service
builder.Services.AddHostedService<CalibrationExpiryCheckerService>();

// API
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Equipment Service API",
        Version = "v1",
        Description = "API for managing inspection equipment, calibration, and maintenance"
    });
    
    c.CustomSchemaIds(type => type.FullName?.Replace("+", "."));
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// database migration
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation("Applying database migrations...");
        await context.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while migrating the database");
    }
}

// middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Equipment Service API v1");
    });
}

app.UseCors();

// health check endpoint
app.MapHealthChecks("/health");

// equipment endpoints
app.MapPost("/api/equipment", RegisterEquipmentEndpoint.Handle);
app.MapGet("/api/equipment", GetAllEquipmentEndpoint.Handle);
app.MapGet("/api/equipment/flagged", GetFlaggedEquipmentEndpoint.Handle);
app.MapGet("/api/equipment/{id:guid}", GetEquipmentEndpoint.Handle);
app.MapPut("/api/equipment/{id:guid}", UpdateEquipmentEndpoint.Handle);
app.MapDelete("/api/equipment/{id:guid}", DecommissionEquipment.Endpoint.Handle);
app.MapPost("/api/equipment/{id:guid}/mark-operational", MarkAsOperational.Endpoint.Handle);
app.MapPost("/api/equipment/{id:guid}/flag", FlagEquipmentEndpoint.Handle);

// calibration endpoints
app.MapPost("/api/equipment/{equipmentId:guid}/calibration", RecordCalibrationEndpoint.Handle);
app.MapPost("/api/equipment/{equipmentId:guid}/calibration/invalidate", InvalidateCalibrationEndpoint.Handle);

// maintenance endpoints
app.MapPost("/api/equipment/{equipmentId:guid}/maintenance/start", StartMaintenanceEndpoint.Handle);
app.MapPost("/api/equipment/{equipmentId:guid}/maintenance/complete", CompleteMaintenanceEndpoint.Handle);

// inspection endpoints
app.MapPost("/api/equipment/{equipmentId:guid}/inspect", DoPreliminaryInspectionEndpoint.Handle);

app.Run();

namespace EquipmentService.Api
{
    public partial class Program { }
}