# Quality Control System

A microservices-based system for monitoring product quality and recording inspection data. Built for PV293 Software Architectures course.

## Architecture Overview

The system consists of 4 microservices:

| Service | Port | Description |
|---------|------|-------------|
| **Product Service** | 5001 | Product definitions, parameters, quality rules |
| **Equipment Service** | 5002 | Inspection equipment registry, calibration, maintenance |
| **Inspection Service** | 5003 | Inspection data ingestion, evaluation, result recording |
| **Non-Conformance Service** | 5004 | NCR lifecycle management, corrective actions |

### Tech Stack
- .NET 10
- ASP.NET Core Web API
- PostgreSQL (single instance, 4 schemas)
- RabbitMQ + MassTransit
- Entity Framework Core
- Docker

## Getting Started

### Prerequisites

1. **Docker Desktop** - [Download](https://www.docker.com/products/docker-desktop/)
   - Windows: Enable WSL 2 integration in Docker Desktop settings
   - Verify: `docker --version` and `docker compose version`

2. **.NET 10 SDK** - [Download](https://dotnet.microsoft.com/download/dotnet/10.0)
   - Verify: `dotnet --version` should show `10.x.x`

3. **IDE** (recommended)
   - [JetBrains Rider](https://www.jetbrains.com/rider/) or
   - [Visual Studio 2022](https://visualstudio.microsoft.com/) or
   - [VS Code](https://code.visualstudio.com/) with C# extension

### First-Time Setup

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd pv293-project
   ```

2. **Start infrastructure** (PostgreSQL + RabbitMQ)
   ```bash
   docker compose up -d postgres rabbitmq
   ```

   On first startup, PostgreSQL automatically runs `scripts/init-db.sql` which creates the 4 database schemas (`product`, `equipment`, `inspection`, `ncr`).

3. **Verify infrastructure is running**
   ```bash
   docker compose ps
   ```
   Both `qcs-postgres` and `qcs-rabbitmq` should show "Up" status.

4. **Restore NuGet packages and build**
   ```bash
   dotnet restore QualityControlSystem.sln
   dotnet build QualityControlSystem.sln
   ```

5. **Run a service** (example: Product Service)
   ```bash
   cd src/ProductService/ProductService.Api
   dotnet run
   ```

6. **Verify the service is running**
   ```bash
   curl http://localhost:5001/health
   # Should return: Healthy
   ```

### Running Services

#### Option 1: Run services locally (recommended for development)

Start infrastructure only:
```bash
docker compose up -d postgres rabbitmq
```

Run each service you're working on in a separate terminal:
```bash
# Terminal 1 - Product Service
cd src/ProductService/ProductService.Api && dotnet run

# Terminal 2 - Equipment Service
cd src/EquipmentService/EquipmentService.Api && dotnet run

# Terminal 3 - Inspection Service
cd src/InspectionService/InspectionService.Api && dotnet run

# Terminal 4 - NCR Service
cd src/NonConformanceService/NonConformanceService.Api && dotnet run
```

#### Option 2: Run everything in Docker

Start all services:
```bash
docker compose up -d
```

Check service health:
```bash
curl http://localhost:5001/health  # Product Service
curl http://localhost:5002/health  # Equipment Service
curl http://localhost:5003/health  # Inspection Service
curl http://localhost:5004/health  # NCR Service
```

View logs:
```bash
docker compose logs -f product-service
```

Stop all services:
```bash
docker compose down
```

### Database Setup

The database uses a **two-step initialization**:

1. **Schema creation** (`scripts/init-db.sql`) - Runs automatically on first PostgreSQL startup, creates the 4 schemas
2. **Table creation** (EF Core migrations) - Each service creates its own tables within its schema

### Database Migrations

Each service manages its own database migrations using EF Core.

**Install EF Core tools** (one-time setup):
```bash
dotnet tool install --global dotnet-ef
```

**Add a new migration** (after adding/modifying entities):
```bash
cd src/ProductService/ProductService.Api
dotnet ef migrations add <MigrationName>
```

**Apply migrations**:
```bash
dotnet ef database update
```

**Verify schemas exist** (if migrations fail):
```bash
docker exec qcs-postgres psql -U postgres -d qualitycontrol -c "\dn"
```

### Useful URLs

| Service | URL |
|---------|-----|
| Product Service | http://localhost:5001 |
| Equipment Service | http://localhost:5002 |
| Inspection Service | http://localhost:5003 |
| NCR Service | http://localhost:5004 |
| RabbitMQ Management | http://localhost:15672 (guest/guest) |
| PostgreSQL | localhost:5432 (postgres/postgres) |

### Running Tests

The project uses a three-tier testing strategy (see [ADR-0006](docs/adr/0006-three-tier-testing-strategy.md)).

**Prerequisites:** Docker must be running for integration and E2E tests (Testcontainers).

```bash
# Run all tests (sequential to avoid container port conflicts)
dotnet test -maxcpucount:1

# Run specific tier
dotnet test tests/Unit/**/*.csproj
dotnet test tests/Integration/**/*.csproj
dotnet test tests/EndToEnd/**/*.csproj

# Run tests for a specific service
dotnet test tests/Unit/ProductService.UnitTests/
dotnet test tests/Integration/ProductService.IntegrationTests/
```

### Troubleshooting

**Port already in use**
```bash
# Find process using the port
lsof -i :5001
# Or on Windows
netstat -ano | findstr :5001
```

**Reset database**
```bash
docker compose down -v  # Removes volumes (data)
docker compose up -d postgres rabbitmq
```

**View service logs**
```bash
# Docker logs
docker compose logs -f <service-name>

# Or run with verbose output locally
dotnet run --verbosity detailed
```

## Project Structure

```
├── docker-compose.yml
├── QualityControlSystem.sln
├── src/
│   ├── Shared/
│   │   └── Shared.Contracts/       # Events, DTOs, Enums
│   ├── ProductService/
│   │   └── ProductService.Api/
│   ├── EquipmentService/
│   │   └── EquipmentService.Api/
│   ├── InspectionService/
│   │   └── InspectionService.Api/
│   └── NonConformanceService/
│       └── NonConformanceService.Api/
├── docs/
│   └── adr/                        # Architecture Decision Records
├── scripts/
│   └── init-db.sql                 # Database initialization
└── tests/
    ├── Shared/Tests.Shared/        # Shared fixtures and builders
    ├── Unit/                       # Unit tests per service
    ├── Integration/                # Integration tests per service
    └── EndToEnd/                   # Cross-service E2E tests
```

## Architecture Decisions

See [docs/adr/](docs/adr/) for Architecture Decision Records:
- [ADR-0001: Use Microservices Architecture](docs/adr/0001-use-microservices-architecture.md)
- [ADR-0002: Use Event-Driven Integration](docs/adr/0002-use-event-driven-integration.md)
- [ADR-0003: Use Single Database with Schemas](docs/adr/0003-use-single-database-with-schemas.md)
- [ADR-0004: Use Vertical Slices Architecture](docs/adr/0004-use-vertical-slices-architecture.md)
- [ADR-0005: Use MassTransit for Messaging](docs/adr/0005-use-masstransit-for-messaging.md)
- [ADR-0006: Three-Tier Testing Strategy](docs/adr/0006-three-tier-testing-strategy.md)

## Event-Driven Communication

Services communicate via domain events published to RabbitMQ:

```
Product Service ──► Inspection Service (quality rules cache)
Equipment Service ──► Inspection Service (equipment status cache)
Inspection Service ──► Equipment Service (failure tracking)
Inspection Service ──► NCR Service (creates NCR on failure)
NCR Service ──► Inspection Service (re-inspection scheduling)
```

## Database Schemas

Single PostgreSQL instance with 4 schemas:
- `product` - Products, parameters, quality rule versions
- `equipment` - Equipment, calibration records, maintenance events
- `inspection` - Inspections, measurements, caches
- `ncr` - Non-conformance reports, corrective actions

## Team

PV293 Software Architectures - Group Project
