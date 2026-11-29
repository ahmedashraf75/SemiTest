# SemiTest — Semiconductor Automated Test Bench & Safety Interlock

A modular monolith test orchestration and physical safety verification platform built with Clean Architecture in **C# and .NET 10**, featuring an interactive web engineering workstation.

![SemiTest Web Workstation Preview](https://img.shields.io/badge/Architecture-Clean%20Modular%20Monolith-blue)
![Status](https://img.shields.io/badge/Build-Passing-brightgreen)
![Tests](https://img.shields.io/badge/Tests-16%20Passed-success)
![Docker](https://img.shields.io/badge/Docker-Ready-2496ed)

---

## 🌟 Interactive Features
- **Visual State Machine Tracker**: Watches execution transition across `Created` $\rightarrow$ `Validating` $\rightarrow$ `SafetyChecking` $\rightarrow$ `Ready` $\rightarrow$ `Running` $\rightarrow$ `Completed` in real time.
- **Physical Safety Interlock**: If stimulus voltage/current violates the device's electrical safety profile (e.g., 8V on a 5V MOSFET), the run is rejected **before any signal is pulsed to the instrument**.
- **Digital SMU (Source Measure Unit) Bench Meter**: High-contrast instrument display mimicking Keithley/Keysight SMUs.
- **5 Demonstration Presets**:
  1. **Standard MOSFET DC Verification** $\rightarrow$ `PASS`
  2. **Overvoltage Safety Violation** (8V on 5V limit) $\rightarrow$ `REJECTED` (Safety Interlock Tripped)
  3. **Defective High-Leakage Die** $\rightarrow$ `FAIL` (Out-of-spec measurement recorded)
  4. **High-Voltage Power Diode** (100V profile) $\rightarrow$ `PASS`
  5. **Instrument Disconnection Fault** (GPIB communication lost) $\rightarrow$ `FAULTED`
- **Traceability Event Log**: Real-time append-only stream of all audit events with timestamps and sequence numbers.
- **Live Yield & Defect Statistics**: Tracks First Pass Yield %, total runs, passes, fails, and faults.

---

## 🚀 Running Locally

```powershell
# Clone and run
dotnet run --project src/SemiTest.Api/SemiTest.Api.csproj
```

Open your browser:
- **Interactive Web App**: [http://localhost:5000](http://localhost:5000)
- **Interactive OpenAPI Console (Scalar)**: [http://localhost:5000/scalar/v1](http://localhost:5000/scalar/v1)

---

## 🌐 Free Cloud Hosting (Deploy for Free)

This project is packaged as a self-contained container that serves both the API and the web UI.

### Option 1: Render.com (Free)
1. Push this repository to GitHub.
2. Sign in to [Render.com](https://render.com) (free account).
3. Click **New +** $\rightarrow$ **Web Service** $\rightarrow$ connect your GitHub repo.
4. Render will automatically detect the included `Dockerfile` and `render.yaml`.
5. Click **Create Web Service** — in 2 minutes, your live site will be accessible to anyone globally!

### Option 2: Railway.app (Free Trial)
1. Click **New Project** $\rightarrow$ **Deploy from GitHub repo**.
2. Railway detects the `Dockerfile` and exposes it automatically.

### Option 3: Fly.io (Free Tier)
```bash
fly launch
fly deploy
```

---

## 🧪 Running Automated Tests

```powershell
dotnet test SemiTest.slnx
```
Runs all 16 tests across `SemiTest.Domain.Tests`, `SemiTest.Infrastructure.Tests`, and `SemiTest.Application.Tests`.
