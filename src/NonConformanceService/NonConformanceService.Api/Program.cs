using System.Text.Json.Serialization;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using NonConformanceService.Api.Domain.Abstractions;
using NonConformanceService.Api.Features.Ncr;
using NonConformanceService.Api.Infrastructure;
using NonConformanceService.Api.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

// database
builder.Services.AddDbContext<NcrDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("Database"),
        npgsqlOptions =>
        {
            // store migrations history in ncr schema
            npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "ncr");
        });
});

// MassTransit + RabbitMQ
builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
    x.AddConsumers(typeof(Program).Assembly);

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

        cfg.ConfigureEndpoints(context);
    });
});

// Add health checks
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Database")!);

// Application services - register application/service implementation
builder.Services.AddScoped<INcrService, NcrService>();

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

// Add swagger for API exploration
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Non-Conformance Service API",
        Version = "v1",
        Description = "API for managing Non-Conformance Reports (NCR) and corrective actions"
    });
});

var app = builder.Build();

// Use exception handling middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

// database migration
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        logger.LogInformation("Applying database migrations...");
        await db.Database.MigrateAsync();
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
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Non-Conformance Service API v1");
    });
}

app.UseCors();

app.MapHealthChecks("/health");
app.MapGet("/", () => "Non-Conformance Service is running");

// Map endpoints using Feature endpoint handlers (consistent style with other services)
app.MapPost("/api/ncr", CreateNcr.Endpoint.Handle);
app.MapGet("/api/ncr", GetNcrs.Endpoint.Handle);
app.MapGet("/api/ncr/open", GetOpenNcrs.Endpoint.Handle);
app.MapGet("/api/ncr/{id:guid}", GetNcrById.Endpoint.Handle);

app.MapPut("/api/ncr/{id:guid}/assign", AssignNcr.Endpoint.Handle);
app.MapPut("/api/ncr/{id:guid}/root-cause", RootCause.Endpoint.Handle);
app.MapPut("/api/ncr/{id:guid}/disposition", DecideDisposition.Endpoint.Handle);
app.MapPut("/api/ncr/{id:guid}/approve", ApproveDisposition.Endpoint.Handle);

app.MapPost("/api/ncr/{id:guid}/corrective-action", AddCorrectiveAction.Endpoint.Handle);
app.MapGet("/api/ncr/{id:guid}/corrective-action", GetCorrectiveActions.Endpoint.Handle);
app.MapPut("/api/ncr/{id:guid}/corrective-action/{actionId:guid}/implement", ImplementCorrectiveAction.Endpoint.Handle);
app.MapPut("/api/ncr/{id:guid}/corrective-action/{actionId:guid}", UpdateCorrectiveAction.Endpoint.Handle);
app.MapPut("/api/ncr/{id:guid}/corrective-action/{actionId:guid}/start", StartCorrectiveAction.Endpoint.Handle);

app.MapPost("/api/ncr/{id:guid}/request-verification", RequestVerification.Endpoint.Handle);
app.MapPut("/api/ncr/{id:guid}/close", CloseNcr.Endpoint.Handle);
app.MapGet("/api/ncr/systemic-issues", GetSystemicIssues.Endpoint.Handle);

app.Run();

namespace NonConformanceService.Api
{
    public partial class Program { }
}