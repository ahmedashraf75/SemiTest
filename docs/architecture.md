# SemiTest Architecture & Technical Design

## 1. System Responsibility
SemiTest ingests test specifications, validates electrical safety limits against device profiles, executes sequential test steps through an abstracted instrument, evaluates observed measurements, and preserves an immutable execution history.

## 2. Separation of Concerns
- **Instructions**: Test specifications, limits, stimulus conditions (`TestSpecification`, `TestStep`).
- **Measurements**: Raw values, units, quality flags, instrument metadata (`Measurement`).
- **Decisions**: Pass / Fail / Error evaluation and test run status transitions (`EvaluationResult`, `TestRunStatus`).

## 3. Execution Engine State Machine
```
[Created] ──> [Validating] ──┬──> [Rejected]
                             │
                             └──> [SafetyChecking] ──┬──> [Rejected]
                                                      │
                                                      └──> [Ready] ──> [Running] ──┬──> [Completed]
                                                                                   ├──> [Faulted]
                                                                                   └──> [Aborted]
```

## 4. REST API Endpoints
| Verb | Endpoint | Purpose |
|------|----------|---------|
| `POST` | `/api/specifications/validate` | Validates specification syntax and JSON Schema |
| `POST` | `/api/test-runs` | Executes a test run for a target device |
| `GET` | `/api/test-runs/{id}` | Retrieves execution report and step measurements |
| `GET` | `/api/test-runs/{id}/events` | Retrieves complete chronological audit trail |
| `GET` | `/api/reports/yield` | Aggregated first-pass yield and failure statistics |
| `GET` | `/api/devices/{id}` | Retrieves device and assigned safety profile |
