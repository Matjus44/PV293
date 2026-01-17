# ADR-0001: Use Microservices Architecture

## Status
Accepted

## Context
We need to design a Quality Control System that handles product quality monitoring, inspection data recording, equipment management, and non-conformance handling. The system has four distinct bounded contexts with different responsibilities and data models.

The assignment requires strict isolation between bounded contexts with loose coupling.

## Decision
We will implement the system as 4 separate microservices, one for each bounded context:
- **Product Service** - Product definitions, parameters, quality rules
- **Equipment Service** - Inspection equipment registry, calibration, maintenance
- **Inspection Service** - Inspection data ingestion, evaluation, result recording
- **Non-Conformance Service** - NCR lifecycle management, corrective actions

Each service will:
- Have its own API
- Own its data (separate database schema)
- Communicate asynchronously via events

## Consequences

**Benefits:**
- Clear separation of concerns between bounded contexts
- Each service can be developed, deployed, and scaled independently
- Teams can work in parallel on different services
- Failure in one service doesn't bring down the entire system

**Drawbacks:**
- Increased operational complexity (4 services to deploy and monitor)
- Network latency for cross-service communication
- Eventual consistency instead of strong consistency
- More complex testing (need integration tests across services)

**Mitigations:**
- Use Docker Compose for local development to simplify running all services
- Implement health checks for monitoring
- Use event-driven architecture for reliable async communication
