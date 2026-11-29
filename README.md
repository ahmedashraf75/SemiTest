# SemiTest — Automated Semiconductor Test Execution & Traceability System

[![Live Demo](https://img.shields.io/badge/Demo-Live%20Online-00d2ff?style=for-the-badge&logo=cloudflare)](https://leaf-dip-detailed-omissions.trycloudflare.com)
[![API Documentation](https://img.shields.io/badge/API%20Docs-Scalar%20OpenAPI-00e676?style=for-the-badge)](https://leaf-dip-detailed-omissions.trycloudflare.com/scalar/v1)
[![Architecture](https://img.shields.io/badge/Architecture-Clean%20Modular%20Monolith-blue?style=for-the-badge)](docs/architecture.md)
[![Build & Tests](https://img.shields.io/badge/Tests-16%20Passed-success?style=for-the-badge)](tests/)
[![Platform](https://img.shields.io/badge/.NET-10.0-purple?style=for-the-badge&logo=dotnet)](src/)
[![Docker](https://img.shields.io/badge/Docker-Ready-2496ed?style=for-the-badge&logo=docker)](Dockerfile)

---

## 🌐 Live System Access

The system is currently deployed and running live:
* **Interactive Engineering Workstation**: [https://leaf-dip-detailed-omissions.trycloudflare.com](https://leaf-dip-detailed-omissions.trycloudflare.com)
* **Interactive OpenAPI & API Console (Scalar)**: [https://leaf-dip-detailed-omissions.trycloudflare.com/scalar/v1](https://leaf-dip-detailed-omissions.trycloudflare.com/scalar/v1)

---

## 🔬 System Overview

**SemiTest** is an industrial-grade automated test execution, safety verification, and traceability orchestrator designed for semiconductor manufacturing and electronic device validation (e.g., power MOSFETs, high-voltage diodes, and discrete semiconductors).

The platform ingests standardized test specifications, validates electrical safety interlocks against hardware device limits, orchestrates sequential test steps across abstracted measurement instrumentation, deterministically evaluates measured parameters, and preserves an immutable, auditable execution trace.

### Separation of Concerns
Industrial test systems demand strict boundaries between three distinct information types:
1. **Instructions (What to test)**: Specifications containing test steps, limits, and stimulus conditions (`TestSpecification`, `TestStep`).
2. **Measurements (What was observed)**: Raw values, units, signal quality flags, and instrument metadata (`Measurement`).
3. **Decisions (Evaluation & Lifecycle)**: Deterministic evaluation of measurements against limits, and execution lifecycle status tracking (`EvaluationResult`, `TestRunStatus`).

---

## 🏗️ Architectural Design

The project is structured as a **Modular Monolith** adhering strictly to **Clean Architecture** principles and the **Dependency Inversion Principle (DIP)**.

```
SemiTest/
├── src/
│   ├── SemiTest.Domain/          # Pure C# enterprise domain logic (0 external dependencies)
│   │   ├── Devices/              # Device entity & safety profile bindings
│   │   ├── Safety/               # DeviceSafetyProfile, SafetyPolicy, Preflight/Per-command rules
│   │   ├── Specifications/       # TestSpecification, TestStep, Limits, Semantic Rules
│   │   ├── Measurements/         # Measurement, MeasurementEvaluator, Quality & Bounds checks
│   │   ├── Execution/            # TestRun Aggregate, State Machine Lifecycle, StepResults
│   │   └── Traceability/         # ExecutionEvent, ExecutionEventType
│   │
│   ├── SemiTest.Application/     # Use cases, orchestration & interface contracts
│   │   ├── Abstractions/         # ITestInstrument, ISafetyChecker, IExecutionEventStore, Repositories
│   │   ├── TestRuns/             # TestExecutionCoordinator, Command/Query Handlers, DTOs
│   │   └── Reports/              # First-Pass Yield (FPY) analytics & defect Pareto queries
│   │
│   ├── SemiTest.Infrastructure/  # Concrete technical implementations
│   │   ├── Specifications/       # JSON Schema Validator (Draft 2020-12 compatible)
│   │   ├── Instruments/          # Simulated Source Measure Unit (SMU) with configurable noise & faults
│   │   ├── Safety/               # Concrete SafetyChecker orchestrator
│   │   └── Persistence/          # EF Core + SQLite relational tables, append-only event store
│   │
│   └── SemiTest.Api/             # REST API & embedded single-page engineering console
│       ├── Controllers/          # TestRunsController, SpecificationsController, ReportsController
│       └── wwwroot/              # High-contrast digital SMU & state machine visualization UI
│
├── tests/
│   ├── SemiTest.Domain.Tests/         # Unit tests (evaluators, bounds, safety policies, FSM)
│   ├── SemiTest.Infrastructure.Tests/ # JSON Schema syntax & structural validation tests
│   └── SemiTest.Application.Tests/    # End-to-end integration tests & safety interlock tests
│
└── docs/
    ├── architecture.md           # Comprehensive architectural blueprint & state diagrams
    └── adr/                      # Architecture Decision Records (ADR 001)
```

---

## 🛡️ Critical Safety Interlock Architecture

Physical hardware protection is treated as a first-class engineering concern:
* **Decoupled Safety Boundaries**: Permitted electrical limits ($V_{\max}$, $I_{\max}$, $P_{\max}$) reside exclusively within an independent `DeviceSafetyProfile` in the database, preventing arbitrary test specifications from overriding physical hardware limits.
* **Two-Stage Verification**:
  1. **Preflight Safety Check**: Evaluates the entire specification against the profile prior to bench initialization.
  2. **Per-Command Safety Check**: Re-verifies stimulus parameters immediately before any instruction is delivered to the instrument.
* **Fail-Safe Guarantee**: If an overvoltage, overcurrent, or excessive power dissipation condition is detected, **the instrument is strictly never pulsed**, preventing catastrophic device destruction.

---

## 🚦 Execution Lifecycle & State Machine

Execution adheres to a deterministic **Finite State Machine (FSM)**:

```
[Created] ──> [Validating] ──┬──> [Rejected]
                             │
                             └──> [SafetyChecking] ──┬──> [Rejected]
                                                      │
                                                      └──> [Ready] ──> [Running] ──┬──> [Completed (Pass/Fail)]
                                                                                   ├──> [Faulted]
                                                                                   └──> [Aborted]
```

### Precise Failure Classification
* **Failed (Defective DUT)**: The component completed execution, but one or more measurements fell outside tolerance limits.
* **Faulted (Infrastructure Error)**: An unexpected hardware or communication failure occurred (e.g., GPIB bus disconnection, instrument timeout).
* **Rejected (Safety Violation)**: Execution was aborted prior to hardware engagement due to safety limit violations or structural schema errors.

---

## 🔌 Hardware Abstraction Layer

The execution engine is decoupled from physical instrumentation via the `ITestInstrument` interface:
```csharp
public interface ITestInstrument
{
    string InstrumentId { get; }
    Task<Measurement> MeasureAsync(MeasurementRequest request, CancellationToken cancellationToken);
    Task ResetAsync(CancellationToken cancellationToken);
}
```
* **Current Implementation**: `SimulatedTestInstrument` generating realistic semiconductor physics measurements (leakage currents in $\mu\text{A}$, $R_{ds(on)}$ in $\text{m}\Omega$, diode forward voltage, and reverse breakdown).
* **Extensibility**: Physical bench equipment (e.g., Keithley 2400 SMU, Keysight DMMs, GPIB/VISA adapters) can be connected by implementing `ITestInstrument` without modifying any domain or application logic.

---

## 📜 Traceability & Regulatory Compliance

For aerospace, automotive (ISO 26262), and mission-critical electronics, knowing the final Pass/Fail verdict alone is insufficient. SemiTest maintains:
1. **Relational Data**: Fast querying for run outcomes, parametric values, and yield reporting.
2. **Append-Only Event Store**: An immutable ledger (`ExecutionEvents`) recording every lifecycle change, command stimulus, raw observed reading, and microsecond timestamp.

---

## 🧪 Automated Test Suite

The solution includes automated unit and integration tests verifying all functional requirements:
```powershell
dotnet test SemiTest.slnx
```
* **Domain Evaluator**: Bounds verification, numerical precision, unit mismatch rejection, degraded quality handling.
* **Safety Policy**: Overvoltage and overcurrent boundary detection, target model validation.
* **Safety Interlock Integration**: Formally proves that **instrument call count is strictly zero** upon safety rejection.
* **State Machine**: Verification of legal state transitions and rejection of invalid state jumps.

---

## 💻 Local Development Setup

### Prerequisites
* [.NET 10 SDK](https://dotnet.microsoft.com/)

### Build and Run
```powershell
# Clone repository
git clone https://github.com/ahmedashraf75/SemiTest.git
cd SemiTest

# Run test suite
dotnet test SemiTest.slnx

# Launch service and web workstation
dotnet run --project src/SemiTest.Api/SemiTest.Api.csproj
```
Navigate to:
* **Web Engineering Workstation**: `http://localhost:5000`
* **Interactive API Console**: `http://localhost:5000/scalar/v1`

---

## 🐳 Containerized Production Deployment

A production multi-stage Docker build is provided:
```powershell
docker build -t semitest:latest .
docker run -d -p 8080:8080 semitest:latest
```

The service is pre-configured with `render.yaml` for containerized hosting on cloud infrastructure (Render, Railway, Fly.io, AWS ECS).

---

## 📄 License
This project is licensed under the MIT License.
