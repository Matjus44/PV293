# ADR-0003: Use Single Database with Schemas

## Status
Accepted

## Context
Each microservice needs its own data store to maintain loose coupling. We have options:
1. Separate database instance per service
2. Single database instance with separate schemas per service
3. Single database with shared tables (not recommended for microservices)

## Decision
We will use a single PostgreSQL instance with four separate schemas:
- `product` - Product Service data
- `equipment` - Equipment Service data
- `inspection` - Inspection Service data
- `ncr` - Non-Conformance Service data

Each service will only access its own schema via EF Core's `HasDefaultSchema()` configuration.

## Consequences

**Benefits:**
- Operational simplicity - one database to backup, monitor, and maintain
- Lower infrastructure costs for a 4-service educational project
- Logical isolation preserved via schema separation
- Easy to inspect data across services during development
- Migration path to separate instances preserved if needed later

**Drawbacks:**
- Services share database resources (CPU, memory, connections)
- Risk of accidentally accessing another service's schema
- Single point of failure for all services
- Less realistic "pure microservices" architecture

**Mitigations:**
- Use EF Core's schema configuration to enforce schema boundaries
- Connection strings include `Search Path=<schema>` to set default schema
- Clear naming conventions for tables and schemas
- For production, this decision can be revisited
