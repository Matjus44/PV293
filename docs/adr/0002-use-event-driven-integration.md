# ADR-0002: Use Event-Driven Integration

## Status
Accepted

## Context
Our microservices need to communicate with each other. For example:
- When a product's quality rule changes, the Inspection Service needs to know
- When an inspection fails, the NCR Service needs to create a non-conformance report
- When an inspection completes, the Equipment Service needs to track consecutive failures

We need to choose between synchronous (REST/gRPC calls) and asynchronous (events/messages) communication.

## Decision
We will use event-driven integration via RabbitMQ message broker. Services will:
- Publish domain events when significant state changes occur
- Subscribe to events they're interested in
- Maintain local caches of data from other services (updated via events)
- Never make synchronous REST calls to other services

## Consequences

**Benefits:**
- Loose coupling - services don't depend on availability of other services at request time
- Resilience - if Equipment Service is down, Inspection Service still works using cached data
- Scalability - services can be scaled independently
- Temporal decoupling - publishers and subscribers don't need to be online at the same time

**Drawbacks:**
- Eventual consistency - there's a delay between event publication and processing
- Complexity - need to handle message ordering, duplicates, and failures
- Debugging is harder - distributed tracing needed to follow event flows
- Local caches can become stale

**Mitigations:**
- Accept eventual consistency (acceptable for this domain - rules don't change every second)
- Use MassTransit which handles retries, dead-letter queues, and message serialization
- Include timestamps and version numbers in events for cache invalidation
