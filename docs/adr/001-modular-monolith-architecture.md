# ADR 001: Modular Monolith with Clean Architecture for SemiTest

## Status
Accepted

## Context
Automated semiconductor test systems require deterministic execution, strict electrical safety enforcement, instrument hardware abstraction, and immutable audit trails. Introducing microservices or distributed queues at this stage would add network latency, operational overhead, and distributed transaction complexity without engineering benefit.

## Decision
We adopted a **Modular Monolith** pattern following **Clean Architecture** principles in C# and .NET:
1. **SemiTest.Domain**: Contains core engineering rules, safety limit validation, measurement evaluation, and state machine lifecycle. Zero external dependencies.
2. **SemiTest.Application**: Coordinates use cases (`TestExecutionCoordinator`), command/query boundaries, and abstract interfaces (`ITestInstrument`, `ISafetyChecker`, `IExecutionEventStore`).
3. **SemiTest.Infrastructure**: Implements database persistence via EF Core and SQLite, JSON Schema validation, and simulated hardware bench adapter (`SimulatedTestInstrument`).
4. **SemiTest.Api**: Exposes REST endpoints and interactive Scalar/OpenAPI interface.

## Consequences
- **Safety Interlock**: Physical or simulated instruments are never energized if preflight safety checks or specification validations fail.
- **Hardware Agnosticism**: Real bench SMUs, DMMs, or scopes can be plugged in by implementing `ITestInstrument` without touching application orchestration.
- **Traceability**: An append-only `ExecutionEvents` log records every lifecycle change alongside relational summary entities.
