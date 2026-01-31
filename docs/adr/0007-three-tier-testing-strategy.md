# ADR-0007: Three-Tier Testing Strategy

## Status
Accepted

## Context
We need to test an event-driven microservices system where services communicate via domain events through RabbitMQ. Testing such systems presents unique challenges:

1. Unit testing message consumers requires mocking the message broker
2. Integration tests need real database interactions with proper schema isolation
3. Cross-service event flows are difficult to verify without running all services together
4. Test isolation is critical to prevent flaky tests in CI/CD pipelines

The testing approach needs to catch bugs at different levels while keeping the test suite maintainable and fast.

## Decision
We will implement a three-tier testing strategy:

### Tier 1: Unit Tests
- Test domain logic and individual consumers in isolation
- Use **MassTransit.Testing InMemoryTestHarness** to simulate message broker
- Use **EF Core InMemoryDatabase** for fast persistence tests
- Mock external dependencies with **NSubstitute**
- Each test uses unique database names (GUID-based) for isolation

Example test structure:
```csharp
services.AddMassTransitTestHarness(cfg => {
    cfg.AddConsumer<HandleQualityRuleCreated>();
});
var harness = provider.GetRequiredService<ITestHarness>();
await harness.Bus.Publish(message);
var consumed = await harness.Consumed.Any<QualityRuleCreated>();
```

### Tier 2: Integration Tests
- Test API endpoints with real database using **WebApplicationFactory**
- Use **Testcontainers.PostgreSql** for real PostgreSQL per service
- Each service has its own `*ServiceFactory` class extending `WebApplicationFactory`
- Tests run against real HTTP endpoints and verify database state
- MassTransit is disabled or uses in-memory transport

### Tier 3: End-to-End Tests
- Test complete event flows across all 4 services
- Use **Testcontainers.PostgreSql** and **Testcontainers.RabbitMq** for infrastructure
- All services run in-process using their WebApplicationFactory
- Verify that events published by one service are consumed by others
- Use polling-based assertions with configurable timeouts

The `E2ETestFixture` orchestrates all services:
```csharp
_postgresContainer = new PostgreSqlBuilder()...Build();
_rabbitMqContainer = new RabbitMqBuilder()...Build();

// Create WebApplicationFactory for each service with test configuration
_productServiceFactory = new WebApplicationFactory<ProductService.Api.Program>()
    .WithWebHostBuilder(builder => {
        builder.ConfigureAppConfiguration(...); // Point to containers
    });
```

## Test Project Structure
```
tests/
├── Shared/
│   └── Tests.Shared/                 # Shared fixtures and builders
│       ├── Fixtures/
│       │   ├── PostgresContainerFixture.cs
│       │   ├── RabbitMqContainerFixture.cs
│       │   └── MultiServiceFixture.cs
│       └── Builders/
│           └── TestDataBuilders.cs
├── Unit/
│   ├── ProductService.UnitTests/
│   ├── EquipmentService.UnitTests/
│   ├── InspectionService.UnitTests/
│   └── NonConformanceService.UnitTests/
├── Integration/
│   ├── ProductService.IntegrationTests/
│   ├── EquipmentService.IntegrationTests/
│   ├── InspectionService.IntegrationTests/
│   └── NonConformanceService.IntegrationTests/
└── EndToEnd/
    └── QualityControlSystem.E2ETests/
        └── Flows/                    # Cross-service event flow tests
```

## Consequences

**Benefits:**
- Unit tests provide fast feedback (< 1 second per test)
- Integration tests verify database interactions without mocking EF Core
- E2E tests catch cross-service integration issues before deployment
- Testcontainers ensure consistent environments across developer machines and CI
- MassTransit.Testing provides realistic consumer testing without real broker overhead
- Each tier catches different categories of bugs

**Drawbacks:**
- E2E tests have slow startup time (~10-30 seconds for container initialization)
- Testcontainers requires Docker to be running
- More test infrastructure code to maintain (fixtures, builders, factories)
- Tests must be run sequentially in CI to avoid port conflicts (`-maxcpucount:1`)

**Mitigations:**
- Container startup is amortized across multiple tests via xUnit fixtures
- Test data builders reduce boilerplate and improve test readability
- Shared fixtures prevent duplicate container creation
- Polling-based assertions handle async event propagation timing

## Running Tests

```bash
# Run all tests (sequential to avoid container conflicts)
dotnet test -maxcpucount:1

# Run specific tier
dotnet test tests/Unit/**/*.csproj
dotnet test tests/Integration/**/*.csproj
dotnet test tests/EndToEnd/**/*.csproj

# Run with verbose output
dotnet test --logger "console;verbosity=detailed"
```
