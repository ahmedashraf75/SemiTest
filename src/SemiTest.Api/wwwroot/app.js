// SemiTest Frontend Controller

const PRESETS = {
  "mosfet-pass": {
    deviceId: 1,
    simulation: { simulateOutOfSpec: false, simulateDisconnection: false, simulateTimeout: false },
    json: {
      schemaVersion: "1.0",
      specificationCode: "MOSFET-TEST-001",
      version: 1,
      deviceModel: "DEMO-MOSFET",
      steps: [
        {
          stepCode: "LEAK-001",
          parameter: "leakage_current",
          unit: "uA",
          minimum: 0.0,
          maximum: 10.0,
          stimulus: { voltage: 4.0, unit: "V" }
        },
        {
          stepCode: "RDSON-001",
          parameter: "on_resistance",
          unit: "mOhm",
          minimum: 10.0,
          maximum: 35.0,
          stimulus: { voltage: 4.5, unit: "V", current: 0.5, currentUnit: "A" }
        }
      ]
    }
  },
  "overvoltage-reject": {
    deviceId: 1,
    simulation: { simulateOutOfSpec: false, simulateDisconnection: false, simulateTimeout: false },
    json: {
      schemaVersion: "1.0",
      specificationCode: "OVERVOLTAGE-UNSAFE-001",
      version: 1,
      deviceModel: "DEMO-MOSFET",
      steps: [
        {
          stepCode: "DANGEROUS-STEP",
          parameter: "leakage_current",
          unit: "uA",
          minimum: 0.0,
          maximum: 10.0,
          stimulus: { voltage: 8.0, unit: "V" } // Exceeds 5.0 V limit!
        }
      ]
    }
  },
  "die-fail": {
    deviceId: 1,
    simulation: { simulateOutOfSpec: true, simulateDisconnection: false, simulateTimeout: false },
    json: {
      schemaVersion: "1.0",
      specificationCode: "MOSFET-DEFECTIVE-DIE",
      version: 1,
      deviceModel: "DEMO-MOSFET",
      steps: [
        {
          stepCode: "LEAK-001",
          parameter: "leakage_current",
          unit: "uA",
          minimum: 0.0,
          maximum: 10.0,
          stimulus: { voltage: 4.0, unit: "V" }
        },
        {
          stepCode: "RDSON-001",
          parameter: "on_resistance",
          unit: "mOhm",
          minimum: 10.0,
          maximum: 35.0,
          stimulus: { voltage: 4.5, unit: "V", current: 0.5, currentUnit: "A" }
        }
      ]
    }
  },
  "diode-pass": {
    deviceId: 2,
    simulation: { simulateOutOfSpec: false, simulateDisconnection: false, simulateTimeout: false },
    json: {
      schemaVersion: "1.0",
      specificationCode: "DIODE-TEST-001",
      version: 1,
      deviceModel: "DEMO-DIODE",
      steps: [
        {
          stepCode: "VF-001",
          parameter: "forward_voltage",
          unit: "V",
          minimum: 0.60,
          maximum: 0.85,
          stimulus: { voltage: 1.0, unit: "V", current: 1.0, currentUnit: "A" }
        },
        {
          stepCode: "VBR-001",
          parameter: "breakdown_voltage",
          unit: "V",
          minimum: 60.0,
          maximum: 80.0,
          stimulus: { voltage: 70.0, unit: "V" }
        }
      ]
    }
  },
  "gpib-fault": {
    deviceId: 1,
    simulation: { simulateOutOfSpec: false, simulateDisconnection: true, simulateTimeout: false },
    json: {
      schemaVersion: "1.0",
      specificationCode: "MOSFET-TEST-001",
      version: 1,
      deviceModel: "DEMO-MOSFET",
      steps: [
        {
          stepCode: "LEAK-001",
          parameter: "leakage_current",
          unit: "uA",
          minimum: 0.0,
          maximum: 10.0,
          stimulus: { voltage: 4.0, unit: "V" }
        }
      ]
    }
  }
};

let currentSimulation = { simulateOutOfSpec: false, simulateDisconnection: false, simulateTimeout: false };
let devicesCache = [];

document.addEventListener("DOMContentLoaded", async () => {
  setupEventListeners();
  await loadDevices();
  applyPreset("mosfet-pass");
  await refreshYieldMetrics();
});

function setupEventListeners() {
  // Preset buttons
  document.querySelectorAll(".preset-btn").forEach(btn => {
    btn.addEventListener("click", () => {
      document.querySelectorAll(".preset-btn").forEach(b => b.classList.remove("active"));
      btn.classList.add("active");
      const presetKey = btn.getAttribute("data-preset");
      applyPreset(presetKey);
    });
  });

  // Device select
  document.getElementById("deviceSelect").addEventListener("change", (e) => {
    updateDeviceCard(parseInt(e.target.value, 10));
  });

  // Delay slider
  const slider = document.getElementById("delaySlider");
  const delayLabel = document.getElementById("delayLabel");
  slider.addEventListener("input", (e) => {
    delayLabel.textContent = `${e.target.value}ms`;
  });

  // Execute button
  document.getElementById("btnExecuteRun").addEventListener("click", executeTestSequence);

  // Validate JSON button
  document.getElementById("btnValidateJson").addEventListener("click", validateSpecJson);
}

async function loadDevices() {
  try {
    const res = await fetch("/api/devices");
    if (res.ok) {
      devicesCache = await res.json();
      const select = document.getElementById("deviceSelect");
      select.innerHTML = "";
      devicesCache.forEach(d => {
        const opt = document.createElement("option");
        opt.value = d.id;
        opt.textContent = `${d.serialNumber} (${d.model})`;
        select.appendChild(opt);
      });
      updateDeviceCard(devicesCache[0]?.id || 1);
    }
  } catch (err) {
    console.error("Failed to load devices", err);
  }
}

function updateDeviceCard(deviceId) {
  const dev = devicesCache.find(d => d.id === deviceId);
  if (!dev || !dev.safetyProfile) return;

  document.getElementById("dutBadge").textContent = dev.model;
  document.getElementById("profileName").textContent = dev.safetyProfile.name;
  document.getElementById("profileMaxV").textContent = `${dev.safetyProfile.maxVoltageVolts} V`;
  document.getElementById("profileMaxI").textContent = `${dev.safetyProfile.maxCurrentAmperes} A`;
  document.getElementById("profileMaxP").textContent = `${dev.safetyProfile.maxPowerWatts} W`;
}

function applyPreset(presetKey) {
  const preset = PRESETS[presetKey];
  if (!preset) return;

  currentSimulation = { ...preset.simulation };

  const expectedModel = preset.json.deviceModel;
  const matchedDevice = devicesCache.find(d => d.model.toUpperCase() === expectedModel.toUpperCase())
    || devicesCache.find(d => d.id === preset.deviceId)
    || devicesCache[0];

  const deviceSelect = document.getElementById("deviceSelect");
  if (matchedDevice) {
    deviceSelect.value = matchedDevice.id;
    updateDeviceCard(matchedDevice.id);
  }

  const editor = document.getElementById("specJsonEditor");
  editor.value = JSON.stringify(preset.json, null, 2);
}

async function validateSpecJson() {
  const rawJson = document.getElementById("specJsonEditor").value;
  try {
    const parsed = JSON.parse(rawJson);
    const res = await fetch("/api/specifications/validate", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(parsed)
    });
    const data = await res.json();
    if (data.valid) {
      alert("✅ Structural JSON Schema Validation Passed! All required fields and constraints match.");
    } else {
      alert(`❌ Schema Validation Failed:\n` + (data.errors ? data.errors.join("\n") : "Invalid specification structure."));
    }
  } catch (err) {
    alert(`❌ Syntax Error in JSON:\n${err.message}`);
  }
}

function resetStateMachine() {
  const nodes = ["snCreated", "snValidating", "snSafetyChecking", "snReady", "snRunning", "snOutcome"];
  nodes.forEach(id => {
    const el = document.getElementById(id);
    el.className = "state-node";
  });
  document.getElementById("outcomeName").textContent = "Outcome";
}

function setNodeState(nodeId, stateClass) {
  const el = document.getElementById(nodeId);
  if (el) el.className = `state-node ${stateClass}`;
}

async function executeTestSequence() {
  const btn = document.getElementById("btnExecuteRun");
  btn.disabled = true;
  btn.innerHTML = `<span>⏳</span><span>Orchestrating Bench...</span>`;

  resetStateMachine();
  setNodeState("snCreated", "active");

  const deviceId = parseInt(document.getElementById("deviceSelect").value, 10);
  if (isNaN(deviceId) || deviceId <= 0) {
    alert("⚠️ Please select a valid Device Under Test (DUT) from the dropdown.");
    btn.disabled = false;
    btn.innerHTML = `<span>▶</span><span>Execute Test Sequence</span>`;
    return;
  }
  const rawJson = document.getElementById("specJsonEditor").value;
  const delayMs = parseInt(document.getElementById("delaySlider").value, 10);
  const stopOnFail = document.getElementById("chkStopOnFail").checked;

  document.getElementById("smuStatusPill").textContent = "ARMED / RUNNING";
  document.getElementById("smuStatusPill").className = "badge badge-warn";

  const payload = {
    deviceId: deviceId,
    rawSpecificationJson: rawJson,
    options: {
      stepDelayMs: delayMs,
      stopOnFirstFailure: stopOnFail
    },
    simulation: currentSimulation
  };

  try {
    const res = await fetch("/api/test-runs", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload)
    });

    const report = await res.json();
    if (!res.ok) {
      alert("❌ Test Execution Error:\n" + (report.error || report.title || "Failed to execute test run."));
      return;
    }

    renderTestReport(report);
    await refreshEvents(report.testRunId);
    await refreshYieldMetrics();
  } catch (err) {
    console.error("Execution error:", err);
    alert("Execution error: " + err.message);
  } finally {
    btn.disabled = false;
    btn.innerHTML = `<span>▶</span><span>Execute Test Sequence</span>`;
  }
}

function renderTestReport(report) {
  const smuStatus = document.getElementById("smuStatusPill");
  const overallBadge = document.getElementById("runOverallResultBadge");
  const outcomeText = document.getElementById("outcomeName");

  outcomeText.textContent = report.overallResult;

  if (report.status === "Rejected") {
    setNodeState("snCreated", "passed");
    setNodeState("snValidating", "passed");
    setNodeState("snSafetyChecking", "rejected");
    setNodeState("snReady", "");
    setNodeState("snRunning", "");
    setNodeState("snOutcome", "rejected");
    smuStatus.textContent = "INTERLOCK TRIPPED";
    smuStatus.className = "badge badge-fail";
    overallBadge.textContent = "SAFETY REJECTED";
    overallBadge.className = "badge badge-fail";
  } else if (report.status === "Completed") {
    setNodeState("snCreated", "passed");
    setNodeState("snValidating", "passed");
    setNodeState("snSafetyChecking", "passed");
    setNodeState("snReady", "passed");
    setNodeState("snRunning", "passed");

    if (report.overallResult === "Passed") {
      setNodeState("snOutcome", "passed");
      smuStatus.textContent = "IDLE (ALL PASSED)";
      smuStatus.className = "badge badge-pass";
      overallBadge.textContent = "OVERALL: PASSED";
      overallBadge.className = "badge badge-pass";
    } else {
      setNodeState("snOutcome", "rejected");
      smuStatus.textContent = "IDLE (DEFECT DETECTED)";
      smuStatus.className = "badge badge-fail";
      overallBadge.textContent = "OVERALL: FAILED";
      overallBadge.className = "badge badge-fail";
    }
  } else if (report.status === "Faulted") {
    setNodeState("snCreated", "passed");
    setNodeState("snValidating", "passed");
    setNodeState("snSafetyChecking", "passed");
    setNodeState("snReady", "passed");
    setNodeState("snRunning", "rejected");
    setNodeState("snOutcome", "rejected");
    smuStatus.textContent = "BUS ERROR / FAULT";
    smuStatus.className = "badge badge-warn";
    overallBadge.textContent = "INSTRUMENT FAULT";
    overallBadge.className = "badge badge-warn";
  }

  // Render Step Results
  const container = document.getElementById("stepResultsContainer");
  if (!report.stepResults || report.stepResults.length === 0) {
    container.innerHTML = `
      <div style="background: rgba(255, 51, 102, 0.1); border: 1px solid var(--accent-red); padding: 1rem; border-radius: 6px;">
        <strong style="color: var(--accent-red);">Execution Halted Before Steps:</strong>
        <p style="font-size: 0.85rem; margin-top: 0.35rem; color: #fff;">${report.statusReason || "Hardware interlock rejected the request."}</p>
      </div>
    `;
    document.getElementById("smuStimulus").textContent = "0.000";
    document.getElementById("smuMeasurement").textContent = "OFF";
    return;
  }

  container.innerHTML = "";
  const lastStep = report.stepResults[report.stepResults.length - 1];

  report.stepResults.forEach(step => {
    const card = document.createElement("div");
    const statusLower = (step.status || "").toLowerCase();
    card.className = `step-card ${statusLower}`;

    const badgeClass = statusLower === "passed" ? "badge-pass" : (statusLower === "failed" ? "badge-fail" : "badge-warn");

    card.innerHTML = `
      <div class="step-info-main">
        <span class="step-code">${step.stepCode} <span class="badge ${badgeClass}">${step.status}</span></span>
        <span class="step-param">Parameter: <code>${step.parameter}</code> • Instrument: <code>${step.instrumentId || "N/A"}</code></span>
        <span style="font-size: 0.72rem; color: #94a3b8; margin-top: 0.2rem;">${step.message || ""}</span>
      </div>
      <div class="step-eval">
        <div class="step-measurement">
          <div class="step-val" style="color: ${statusLower === 'passed' ? 'var(--accent-green)' : 'var(--accent-red)'}">
            ${step.measuredValue !== null ? step.measuredValue : "N/A"} <span style="font-size:0.8rem">${step.unit}</span>
          </div>
          <div class="step-limits">Limits: [${step.minimum}, ${step.maximum}] ${step.unit}</div>
        </div>
      </div>
    `;
    container.appendChild(card);
  });

  // Update SMU Display with final measured step
  if (lastStep && lastStep.measuredValue !== null) {
    document.getElementById("smuStimulus").textContent = "PULSED";
    document.getElementById("smuMeasurement").textContent = lastStep.measuredValue;
    document.getElementById("smuMeasurementUnit").textContent = lastStep.unit;
    document.getElementById("smuMeasurement").style.color = lastStep.status === "Passed" ? "var(--accent-green)" : "var(--accent-red)";
  }
}

async function refreshEvents(runId) {
  if (!runId) return;
  try {
    const res = await fetch(`/api/test-runs/${runId}/events`);
    if (!res.ok) return;

    const events = await res.json();
    const stream = document.getElementById("eventsStream");
    document.getElementById("eventCountBadge").textContent = `${events.length} Events`;

    stream.innerHTML = "";
    events.forEach(evt => {
      const row = document.createElement("div");
      const isErr = evt.eventType.includes("Rejected") || evt.eventType.includes("Failed") || evt.eventType.includes("Faulted");
      const isPass = evt.eventType.includes("Passed") || evt.eventType.includes("Completed");
      row.className = `event-row ${isErr ? "err" : (isPass ? "success" : "")}`;

      const time = new Date(evt.occurredAt).toLocaleTimeString();
      row.innerHTML = `
        <div class="event-meta">
          <span>Seq #${evt.sequenceNumber}</span>
          <span>${time}</span>
        </div>
        <div class="event-type">${evt.eventType}</div>
        <div class="event-desc">${evt.details}</div>
      `;
      stream.appendChild(row);
    });

    // Auto-scroll to latest event
    stream.scrollTop = stream.scrollHeight;
  } catch (err) {
    console.error("Failed to load events", err);
  }
}

async function refreshYieldMetrics() {
  try {
    const res = await fetch("/api/reports/yield");
    if (!res.ok) return;

    const yieldData = await res.json();
    document.getElementById("statYield").textContent = `${yieldData.yieldPercentage}%`;
    document.getElementById("statTotal").textContent = yieldData.totalRuns;
    document.getElementById("statPassed").textContent = yieldData.passedRuns;
    document.getElementById("statFailed").textContent = yieldData.failedRuns;
    document.getElementById("statFaulted").textContent = yieldData.faultedRuns;
    document.getElementById("statRejected").textContent = yieldData.abortedRuns;
  } catch (err) {
    console.error("Failed to load yield metrics", err);
  }
}
