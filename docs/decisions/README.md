# Architecture Decision Records (ADRs)

This directory contains the immutable Architecture Decision Records for MathFirst. ADRs capture significant architectural, technological, and structural decisions along with their context, rationale, and consequences.

---

## 1. ADR Governance & Standards

1. **When to Create an ADR**: An ADR is required whenever a material architecture, framework, technology stack, or data storage decision with serious alternatives is evaluated.
2. **Permanent Numbering**: Decisions are numbered sequentially starting from `ADR-0001-<short-title>.md`.
3. **No Reuse of Numbers**: Once assigned, an ADR number is permanent. If a decision is superseded, a new ADR is authored with a new number and explicitly marks the prior record as superseded.

---

## 2. ADR Lifecycle Statuses

- **`Proposed`**: Under evaluation and discussion. Not yet approved.
- **`Accepted`**: Approved and active architecture baseline.
- **`Superseded`**: Replaced by a subsequent decision (must reference `Superseded by ADR-XXXX`).
- **`Deprecated`**: No longer applicable; decision retired without direct replacement.

---

## 3. Standard ADR Document Structure

Every ADR must contain the following sections:
- **Status**: Current lifecycle status (`Proposed`, `Accepted`, `Superseded`, `Deprecated`).
- **Date**: YYYY-MM-DD of authoring/decision.
- **Context**: Problem statement, background, constraints, and driving factors.
- **Decision**: The specific technical or architectural choice being adopted.
- **Consequences**: Positive, neutral, and negative impacts resulting from the decision.
- **Alternatives**: Other viable options considered and specific reasons why they were rejected.

---

## 4. ADR Registry

| ADR ID | Title | Status | Date |
|---|---|---|---|
| [ADR-0001](ADR-0001-cross-platform-application-topology-and-stack-baseline.md) | Cross-Platform Application Topology and Stack Baseline | Accepted | 2026-09-07 |
| [ADR-0002](ADR-0002-offline-execution-and-local-persistence-boundary.md) | Offline Execution and Local Persistence Boundary | Accepted | 2026-09-07 |
| [ADR-0003](ADR-0003-independent-operation-progression-and-open-ended-fact-space.md) | Independent Operation Progression and Open-Ended Fact Space | Accepted (Addition structured bands superseded by ADR-0014) | 2026-09-08 |
| [ADR-0004](ADR-0004-adaptive-pace-fast-acquisition-and-practice-interventions.md) | Adaptive Pace, Fast Acquisition, and Practice Interventions | Accepted | 2026-09-11 |
| [ADR-0005](ADR-0005-acclimation-timing-and-rapid-dense-progression.md) | Acclimation Timing and Rapid Dense Progression | Accepted | 2026-09-11 |
| [ADR-0006](ADR-0006-android-packaging-signing-and-manifest-release-security.md) | Android Packaging, Signing Protocols, and Manifest Release Security | Accepted | 2026-09-11 |
| [ADR-0007](ADR-0007-curriculum-fact-eligibility-invariant-and-startup-resilience.md) | Curriculum Fact Eligibility Invariant and Startup Resilience | Accepted | 2026-09-18 |
| [ADR-0008](ADR-0008-independent-per-operation-role-ordinals-and-practice-configuration-reconciliation.md) | Independent Per-Operation Role Ordinals and Practice-Configuration Reconciliation | Accepted | 2026-09-20 |
| [ADR-0009](ADR-0009-guided-four-operation-number-space-gate.md) | Guided Four-Operation Number-Space Gate | Accepted | 2026-09-20 |
| [ADR-0010](ADR-0010-evidence-adaptive-discovery-operation-specific-guided-decoupling-and-pace-calibration.md) | Evidence-Adaptive Discovery, Operation-Specific Guided Decoupling, and Pace Calibration | Accepted | 2026-09-26 |
| [ADR-0011](ADR-0011-tester-telemetry-persistence-export-and-share.md) | Tester Telemetry Persistence, Export, and Share | Accepted | 2026-09-28 |
| [ADR-0012](ADR-0012-cumulative-operation-unlock-progression-and-monotonic-curriculum-stage.md) | Cumulative Operation Unlock Progression and Monotonic Curriculum Stage | Accepted (§3 superseded by ADR-0013) | 2026-10-07 |
| [ADR-0013](ADR-0013-d10-proficiency-gated-operation-unlock.md) | D10 Proficiency-Gated Operation Unlock | Accepted | 2026-10-30 |
| [ADR-0014](ADR-0014-incremental-addition-operand-frontier.md) | Incremental Addition Operand Frontier | Accepted | 2026-10-31 |
| [ADR-0015](ADR-0015-adaptive-combat-audio.md) | Adaptive Combat Audio | Proposed | 2026-12-10 |

