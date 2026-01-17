# ADR-0005: Use MassTransit for Messaging

## Status
Accepted

## Context
We need a library to handle messaging with RabbitMQ. Options:
1. **RabbitMQ.Client** - Low-level direct access to RabbitMQ
2. **MassTransit** - Higher-level abstraction over message brokers
3. **NServiceBus** - Enterprise service bus (commercial)

## Decision
We will use MassTransit v8.3.x (open-source, Apache 2.0 license) for all messaging.

Note: MassTransit v9+ requires a commercial license. We specifically chose v8.x which remains open-source and will receive security patches through at least end of 2026.

## Consequences

**Benefits:**
- Higher-level abstraction - focus on business logic, not messaging plumbing
- Built-in retry policies and error handling
- Dead-letter queue support out of the box
- Automatic serialization/deserialization of messages
- Consumer discovery via assembly scanning
- Supports multiple message brokers (can switch from RabbitMQ if needed)
- Well-documented with active community

**Drawbacks:**
- Learning curve for MassTransit concepts
- Less control over low-level RabbitMQ features
- Additional abstraction layer adds some overhead
- v9+ is commercial (must stay on v8.x for open-source)

**Mitigations:**
- Use MassTransit's documentation and samples
- Version lock to 8.3.x to avoid accidental upgrade to commercial version
- The abstraction overhead is negligible for our use case
