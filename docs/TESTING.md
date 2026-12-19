# MathFirst Testing Standards & Evidence Principles

This document defines the authoritative testing taxonomy, evidence boundaries, validation protocols, and privacy safeguards for MathFirst.

---

## 1. Test Scope Taxonomy

All automated testing in MathFirst is categorized into distinct scope layers:

| Scope Layer | Focus | Typical Boundaries |
|---|---|---|
| **Unit Tests** | Isolated pure functions, domain logic, and mathematical algorithms. | In-memory, zero I/O, zero network, deterministic. |
| **Integration Tests** | Interactions between multiple internal modules or persistence adapters. | Temporary local directories, synthetic fixtures, mock services. |
| **Contract / API Tests** | Protocol and data serialization conformance. | Schema validation, contract invariants, offline fixtures. |
| **Adapter Conformance Tests** | Conformance of platform persistence adapters against the shared persistence contract. | Unified reusable test contract verifying atomicity, revision conflicts, versioning, corruption handling, and reopen persistence. |
| **Build Checks** | Compilation, type checking, and raw artifact generation. | Build tool verification, clean compilation, zero warnings. |
| **GUI / UI Tests** | User interface interactions and rendering logic. | Headless test harnesses, component snapshots, synthetic events. |
| **Package Validation** | Distribution package integrity and file layout. | Archive inspection, manifest checks. |

---

## 2. Evidence Boundaries & Non-Extrapolation

- **Strict Evidence Truth**: Agent reports must claim only what was explicitly executed and proven.
- A passing unit test suite does **not** prove end-to-end integration.
- A successful build does **not** prove runtime behavioral correctness.
- A clean linter check does **not** prove absence of functional bugs.

---

## 3. Real Private User Data Protection

Automated test suites and test runners must **NEVER**:
- Open or read real private user documents or directories.
- Copy, migrate, alter, or delete real user data.
- Run tests against production user environments without explicit authorization.

### Permitted Test Fixtures
All automated testing must use:
- Synthetic in-memory fixtures.
- Isolated temporary filesystem directories (e.g. wiped after test run).
- Mock HTTP and network interceptors.
- Deterministic clocks and fixed timestamps.

---

## 4. Deterministic & Offline Defaults

- **Offline by Default**: All automated unit and integration tests must run fully offline without dependencies on external network services.
- **Deterministic**: Tests must not rely on non-deterministic seeds, wall-clock timing, or race conditions.
- Tests requiring live external network APIs must be explicitly tagged and isolated into optional suites requiring affirmative opt-in.

---

## 5. Fail-Closed Validation Policy

- Testing tools, validation scripts, and test runners must operate on a **fail-closed** model: any error, timeout, or ambiguity is treated as a test failure.
- `TEST_ONLY` and `FULL_VALIDATION` modes must **never** perform automatic code repairs or silent retry loops. Failures must be accurately reported in the technical output.

---

## 6. Pre-Technology-Stack Full Validation Concept

Before a language runtime or application technology stack is selected, `FULL_VALIDATION` evaluates repository and documentation integrity via:
1. **Governance & File Presence**: Verify all required repository files and paths exist.
2. **Markdown Link Integrity**: Verify that all repository-relative Markdown links resolve to existing files and valid anchors.
3. **Candidate Diff & Whitespace Audit**: Run `git diff --check <verified-base>...HEAD` against the dynamically verified base branch/commit to ensure no trailing whitespace or corrupt line endings exist in the candidate commit.
4. **Git Hygiene Audit**: Verify `git status` is clean on candidate HEAD and no unexpected untracked artifacts or temporary files are present.

*Note: Canonical stack-specific validation commands will be introduced when the product technology stack is formally established.*

---

## 7. MF-UX-002 Contextual-Copy Contracts

Contextual practice-gate tests must use deterministic clocks and synthetic learner state. They verify deterministic stable-hash selection with ordered per-trigger recency rollover and an effective exclusion window of `min(pool.Count - 1, 5)`; the selector contract includes its deterministic recency state and must not be represented as a raw-argument-only pure function.

The corpus contract verifies English, German, and Russian physical-ID and placeholder parity (55 IDs per locale, 165 localized strings total), unique visible text within each locale and trigger pool, normalized locale behavior, and static Ready/Paused fallback. Gate-presentation tests verify no selection rotation on ordinary rerender, navigation, or route recreation; same-ID re-localization on language change; and invalidation after learner-state reset or authoritative reload.

Persistence/lifecycle coverage verifies the authoritative latest-accepted-practice read model across cold startup, successful persistence, reset, and recovery, plus contextual Background Resume selection for immediate and deferred final gate transitions. These tests also preserve learning-state isolation: contextual copy must not alter curriculum, progression, learning evidence, FSRS, answer semantics, or Schema V5. The final implementation review recorded 497 Core tests passed, 0 failed, 0 skipped, a Windows build with 0 warnings and 0 errors, and passing `git diff --check`; this evidence does not claim the separate `FULL_VALIDATION` lifecycle step.

---

## 8. MF-UX-003 Identity, Version, and Native-Visual Contracts

MF-UX-003 contract coverage verifies canonical identity project properties, `ApplicationTitle` projection into Product and AssemblyTitle metadata, and canonical `ApplicationDisplayVersion`/`ApplicationVersion` inputs. `AppBuildInfoMetadataParser` coverage verifies complete valid metadata and fail-closed behavior for missing, blank, invalid display-version, and non-positive or non-invariant build values; `AppBuildInfo` must delegate to that shared parser.

Presentation and asset contracts verify localization parity; localized Settings version/build display; structural SVG safety; native-host XAML structure and light/dark backgrounds; Android palette, application identity, adaptive icon, and splash identity; Windows unpackaged identity; absence of removed template payloads; localized Not Found content; and the language-neutral startup placeholder. These checks are source/contract verification and do not replace device validation.

Focused implementation evidence recorded 50 passed tests after slice 1 and 64 passed, 0 failed, and 0 skipped after slice 2. Targeted Windows builds recorded 0 warnings and 0 errors for both slices; the second slice also recorded an Android build with 0 warnings and 0 errors. Review remediation began with 2 failing and 8 passing tests, then finished with 26 passed, 0 failed, and 0 skipped, plus targeted Windows and Android builds with 0 warnings and 0 errors. The documentation-inclusive candidate has not undergone formal `FULL_VALIDATION`; no release build, AAB packaging, or real-device validation is claimed.

---

## 9. MF-STAB-001 Practice Progression and HUD Stabilization Contracts

MF-STAB-001 regression coverage verifies the sole Multiplication BandIndex-0 (`MUL-D01`) bootstrap: 12 qualifying accepted attempts after `BandStartedPracticePosition`, at least 11 correct and fluent, 8 owned-frontier attempts, four distinct owned facts, and complete dense coverage. It also verifies that the standard 40/38/34/20/`min(16, owned-frontier-size)` profile remains unchanged for Addition, Subtraction, Division, and Multiplication BandIndex 1 and later; retained existing learner evidence is rehydrated compatibly without migration or intentional backward movement.

Selector contracts preserve ten-slot operation/role scheduling, deterministic ranking, remediation priority, exact FactId cooldown distance 3, Addition/Multiplication mirror cooldown distance 3, maximum preferred same-operation streak 2, FactIds, FSRS architecture, and Schema V5. Timing coverage verifies that every new fact has a fixed 30,000 ms deadline independent of streak and that latency/FSRS classification remains separate: Correct at <= 1000 ms is Easy, 1001–2500 ms is Good, above 2500 ms is Hard, and Incorrect/Timeout is Again.

Presentation coverage verifies red danger Pause semantics; hidden pre-Start score; exactly one transient score after Start; four independent HUD stages in Addition/Subtraction/Multiplication/Division order; fail-closed unavailable stages; stable curriculum and cached diagnostics on timer-only render refreshes; responsive four-column/two-column HUD structure; accessible labels; and English, German, and Russian localization parity. It does not imply a broad keypad or training-card redesign.

---

## 10. MF-LEARN-002 Adaptive Pace, Fast Acquisition, and Practice Interventions Contracts

MF-LEARN-002 contract and regression coverage validates the complete adaptive learning loop, Schema V6 persistence, and practice interaction architecture across 708 automated tests in `MathFirst.Core.Tests`:

1. **Adaptive Pace & Deadlines**:
   - Multi-level hierarchical shrinkage pace estimation ($P_0=4500\text{ ms}$; learner $W=12, N=30$; operation $W=8, N=20$; band $W=6, N=15$; fact $W=4, N=5$) clamped to $[600, 12000]\text{ ms}$.
   - Exact-fact instability allowance: $+1000\text{ ms}$ for Incorrect, $+1500\text{ ms}$ for Timeout across the last 5 attempts, clamped to $[0, 3000]\text{ ms}$.
   - Answer deadline: $\lceil (2 \cdot P_{\text{fact}} + \text{Allowance}) / 100 \rceil \cdot 100\text{ ms}$, clamped to $[3000, 30000]\text{ ms}$, with cold baseline $9000\text{ ms}$.
2. **Adaptive Fluency & Rating Mapping**:
   - FSRS ratings adapt dynamically to fact pace: Easy $\le \text{clamp}(\lfloor 0.85 \cdot P_{\text{fact}} \rceil, 600, 2000)\text{ ms}$, Good $\le \text{clamp}(\lfloor 1.25 \cdot P_{\text{fact}} \rceil, 1500, 4000)\text{ ms}$, Hard $> \text{FluencyThreshold}$, and Again on error or timeout.
   - Schema V6 stores persisted `attempt_history.is_fluent` (`CHECK (is_fluent IN (0, 1)) CHECK (is_fluent = 0 OR (is_correct = 1 AND outcome = 'Correct'))`).
   - Lossless migration backfills valid attempts with `ResponseLatencyMs <= 2500` and `Outcome == 'Correct'` as `is_fluent = 1`, preserving `NULL` PracticePosition for migrated V4 attempts.
3. **Fast Acquisition for Dense Bands**:
   - Dense bands with owned frontier size $N \in [1, 12]$ advance immediately upon 100% Correct and raw response latency $\le 2000\text{ ms}$ on the first positioned encounter of all $N$ owned facts.
   - Clean qualifying prefix rule requires no intervening errors or timeouts in the same-operation qualifying prefix.
   - Horizon rule completes within the phase-aware $N$-th requested-New role horizon derived from operation/role scheduling.
4. **Role-Specific Selector Chains**:
   - Explicit chains for `Requested New`, `Requested Due`, `Requested Maintenance`, and `Requested Frontier` eliminate `AnyMaterialized`.
   - `Early Review` ($\text{DuePracticePosition} > \text{prospectivePosition}$, not in remediation) acts as a strictly bounded liveness bridge.
   - Cooldown relaxation (mirror then exact) occurs strictly within the selected semantic pool.
   - Remediation priority override triggers for scheduled operations with `NeedsRemediation == true` when $\text{prospectivePosition} \ge \text{LastReviewPracticePosition} + 4$.
5. **Repeated-Error Teaching Overlay**:
   - Session-local 2nd consecutive error on the same exact `FactId` displays canonical equation teaching overlay.
   - Deliberate acknowledgement ("I understand") resumes practice without generating attempt records, incrementing Practice Position, or mutating FSRS card state.
6. **Session Check-ins & Zero-Timing Pause**:
   - Checkpoint triggers every 20 accepted attempts, presenting correct count and median latency of correct attempts only.
   - "Keep Going" resumes immediately; "Take a Break" engages the Pause state with guaranteed zero-timing measurement on resume.
7. **Clean Practice HUD**:
   - Practice screen removes transient session score and progress indicators for distraction-free practice.
   - Pause button is styled in danger red.

### Verification Evidence (Historical Package Delivery)
- **Automated Test Suite**: 708 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Independent Review**: Package-wide post-correction independent review approved (`REVIEW_PASS`).
- **Delivery Status**: Merged into `main` via PR #15 at commit `b2c5a43707167d5f6720d66834ebbbd3c6ede1d1`.

---

## 11. MF-LEARN-003 Acclimation Timing, Rapid Dense Expansion, and Keypad Defaults Contracts

MF-LEARN-003 contract, regression, and simulation coverage validates the acclimation timing model, keypad preferences, Coverage-First selection, bounded latest-per-frontier persistence, correctness-driven Dense progression, and editable multi-digit input handling across 790 automated tests in `MathFirst.Core.Tests`:

1. **Answer-Length Acclimation Deadlines & Durable Proof**:
   - Durable fact proof: Fact is proven iff `ItemLearningState.CorrectAttempts > 0`.
   - Digit-aware novelty floors for unproven facts: 1 digit = $15000\text{ ms}$, 2 digits = $20000\text{ ms}$, 3 digits = $25000\text{ ms}$, 4+ digits = $30000\text{ ms}$ derived from canonical non-negative correct result using integer arithmetic ($0$ is 1 digit).
   - Multi-digit entry allowance: $+1000\text{ ms} \cdot \max(0, \text{DigitCount} - 1)$.
   - Adaptive deadline: $\lceil (2 \cdot P_{\text{fact}} + \text{InstabilityAllowanceMs} + \text{EntryAllowanceMs}) / 100 \rceil \cdot 100\text{ ms}$, clamped $[3000, 30000]\text{ ms}$.
   - Effective deadline: Proven $\implies \text{AdaptiveDeadline}$; Unproven $\implies \min(30000, \max(\text{AdaptiveDeadline}, \text{NoveltyFloor}))$.
   - Strict non-interference: Latency measurement, adaptive fluency thresholds, `IsFluent`, and FSRS ratings remain unaffected by novelty deadline floors.
2. **Keypad Defaults & Ordering**:
   - Default/fallback is `Numpad` across missing, null, or invalid stored preference values.
   - Visual option order in Onboarding and Settings presents Numpad first (left) and Phone second (right).
   - Storage enum values remain `Phone = 0`, `Numpad = 1`. Explicitly stored preferences remain preserved.
   - Initial Home backing state and Full Local Reset default to Numpad.
3. **Coverage-First Dense Selection & Materialization Safety (Historical Baseline & Reconciled Authority)**:
   - Historical selector precedence: 1. eligible Remediation ($\ge 4$ distance); 2. Dense Coverage-First New; 3. ordinary requested-role chains.
   - Reconciled under current requested-role review authority (MF-STAB-002 / MF-STAB-003 / MF-LEARN-004): Unseen Dense material does not globally or unconditionally override non-New roles (`Due`, `Maintenance`, `Frontier`). Dense New introductions occur during designated `Requested New` opportunities (4 slots per 10-attempt period), giving learners balanced review and retention opportunities alongside new curriculum acquisition.
   - Materialization invariant: Unmaterialized facts enter practice strictly via explicit `Requested New` turns when unmaterialized candidates exist and are presentation-eligible. Non-New resolved roles strictly cannot materialize facts.
   - Structured bands are isolated from Coverage-First selection.
4. **Authoritative Latest-per-Frontier Persistence & Schema V6 Index**:
   - Store contract `ILearnerStore.LoadLatestFrontierAttemptsAsync` queries at most one latest positioned attempt per requested frontier fact for `PracticePosition > BandStartedPracticePosition`.
   - Bounded query scope: Frontier is bounded by current Dense band ($N \le 25$).
   - Schema V6 partial index `ix_attempt_history_operation_fact_position` on `attempt_history(operation, fact_id, practice_position DESC) WHERE practice_position IS NOT NULL` is initialized/repaired idempotently across fresh V6, existing V6, and migrations.
   - Verified >40-attempt evidence case ensuring progression is evaluated over all attempts since band start, not truncated by the recent 40 window.
5. **Correctness-Driven Dense Progression ($C \cdot 10 \ge N \cdot 9$)**:
   - Complete frontier coverage required before progression evaluation.
   - In-memory candidate overlay pre-evaluates progression before atomic persistence commit.
   - Error and timeout recovery: Latest positioned outcome is authoritative (an error followed by a correct answer votes Correct).
   - Slow / non-fluent Correct answers count as Correct for Dense progression.
   - Threshold conformance: $N=2..9 \implies 100\%$ Correct required; $N=10 \implies 9$ Correct; $N=11 \implies 10$; $N=12 \implies 11$; $N=20 \implies 18$; $N=25 \implies 23$.
   - Structured band isolation: Structured bands strictly retain the rolling 40-attempt gate ($\ge 38$ Correct, $\ge 34$ Fluent, $\ge 20$ frontier, $\ge \min(16, N)$ distinct, 16 introductions).
   - Fast Acquisition and `FastAcquisitionEvaluator` are retired.
   - `MUL-D01` 12-attempt special bootstrap is retired; `MUL-D01` follows the universal Dense progression rule ($N=4 \implies 4$ Correct).
6. **Weak-Fact Continuity, Atomicity & Restart Equivalence**:
   - Weak facts in $\ge 90\%$ advanced bands remain in `ItemLearningState`, FSRS card state, and remediation queues.
   - Persistence failure does not publish or mutate learner state; recovery reloads durable state.
   - Progression is restart-stable without ephemeral session markers.
   - Terminal safety: Terminal bands (`ADD-P8-D0`, `SUB-P8-D0`, `MUL-P7-SCALED`, `DIV-P7-SCALED`) do not synthesize unsafe successors.
7. **Deterministic Progression Simulations**:
   - Ideal all-Correct simulation validates early expansion: DIV-D01 $\to$ D02 at position 8, SUB-D01 $\to$ D02 at position 10, ADD-D01 $\to$ D02 at position 13, MUL-D01 $\to$ D02 at position 15 (all 4 initial bands advanced by position 15).
   - Validated positions: Position 20 (all D02), Position 50 (ADD-D03, SUB-D04, MUL-D03, DIV-D04), Position 100 (ADD-D05, SUB-D06, MUL-D05, DIV-D05).
8. **Editable Incomplete Multi-Digit Input and Auto-Submission Coverage**:
   - Multi-digit pending editability: Wrong first digit of a multi-digit answer (e.g. entering `1` for `6 × 6 = 36`) keeps the partial buffer editable and pending without submitting or mutating learning state.
   - Backspace / Delete correction: Backspace removes the trailing digit from an incomplete buffer; empty-buffer Backspace is a safe no-op.
   - Full wrong digit count submission: Typing the full expected digit count (e.g. `12` for `36`) auto-submits exactly once as Incorrect without post-submission editing.
   - Single-digit immediate submission: One-digit expected answers auto-submit immediately on the first digit for both correct and incorrect inputs.
   - Multi-digit (3/4-digit) partial editability: Intermediate lengths (e.g. entering `1` then `14` for `144`) remain pending and editable until full length is reached.
   - Timer continuity through edits: Partial entry, pauses, and Backspace deletions do not reset the active response timer; measured `ResponseLatencyMs` spans the full active duration.
   - Partial-input timeout semantics: If the deadline expires while a partial buffer exists, it is recorded as `AttemptOutcome.Timeout` without creating an Incorrect attempt or submitting partial buffer digits.
   - Input-path parity: Physical keyboard number row, physical Numpad, and on-screen keypad share identical buffering and auto-submission semantics.
   - Learning-state boundary: Incomplete buffers do not mutate `PracticePosition`, `ItemLearningState`, attempt history, FSRS state, or progression counters.

### Verification Evidence (MF-LEARN-003)
- **Targeted Reviewed Test Suites**:
  - `ResponsiveAndCorrectAnswerFlowTests`: 42 passed
  - `NumericInputAndKeypadTests`: 65 passed
  - `TimedTrainingOutcomeTests`: 46 passed
  - `AdaptivePaceRuntimeTests`: 66 passed
  - `AndroidInputContractTests`: 14 passed
  - `WindowsUxContractTests`: 11 passed
  - `AdaptiveLearningUxCompletionTests`: 17 passed
- **Full Core Test Suite**: 790 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Independent Review**: Package-wide corrective independent review approved (`REVIEW_PASS`).
- **Lifecycle Status**: Merged to `main` via PR #16 at commit `9a9e5c43d1f1685cf21e766e0890b790ab09040c`.

---

## 12. MF-REL-001 Android Packaging and Release Automation Contracts

MF-REL-001 contract, hygiene, and validation coverage enforces Android App Bundle packaging invariants across automated test suites in `MathFirst.Core.Tests`:

1. **Manifest and Backup Policy Contracts (`AndroidPackagingContractTests`)**:
   - Asserts total absence of network permissions (`android.permission.INTERNET`, `android.permission.ACCESS_NETWORK_STATE`).
   - Asserts `android:allowBackup="true"`, `android:supportsRtl="true"`, and approved native icon references.
   - Asserts canonical application ID `com.tachiguro.mathfirst`, display version `1.0`, build `1`, target framework `net11.0-android37.0`, and Android minimum SDK `24.0`.
   - Asserts `.gitignore` contains explicit fail-closed ignore rules for keystores (`*.keystore`, `*.jks`, `*.p12`, `*.pfx`), secret configurations (`signing.properties`, `.env`), and release artifacts (`artifacts/`, `*.aab`, `*.apk`).
   - Asserts multi-generation backup rules: API 24–27 deny-all fallback across 9 storage domains, API 28–30 device-to-device-only for learner SQLite files (`mathfirst_learner.db`, `mathfirst_learner.db-wal`, `mathfirst_learner.db-shm`), and API 31+ deny-all cloud backup with device transfer restricted to learner SQLite files.
   - Asserts ADR-0006 architectural boundaries and terminology.

2. **Release Packaging Script & Tool Invariants (`AabPackagingScriptValidationTests`)**:
   - Asserts `PackageRequest` and CLI reject Debug configuration, dirty escape hatches, and unknown options.
   - Asserts `RepositoryPolicy` enforces clean working tree, clean index, zero untracked files, 40-character SHA matching `HEAD`, exact branch for `SourceCandidate`, and synchronized `main` (`HEAD == local main == origin/main`) for `Distributable`.
   - Asserts `VersionPolicy` delegates to shared `AppBuildInfoMetadataParser` contract, rejects invalid overrides, and accepts valid overrides.
   - Asserts MSBuild property evaluation invocation and JSON parsing.
   - Asserts fail-closed external process execution.
   - Asserts `SigningPolicy` rejects missing/empty alias, malformed fingerprints, relative secret paths, missing files, repository/artifact-contained files, and reparse-point paths.
   - Asserts `SigningInputs` exposes no plaintext passwords and `publish` invocation passes password files via `AndroidSigningStorePass=file:...` and `AndroidSigningKeyPass=file:...`.
   - Asserts `ArtifactWorkspace` fixed hierarchy, path-escape rejection, reparse-point rejection, single-AAB discovery, promotion collision rejection, unvalidated distributable rejection, incomplete provenance rejection, atomic directory move, and owned-staging cleanup.
   - Asserts artifact naming format: `MathFirst-v{DisplayVersion}-b{BuildNumber}-{ShortCommit}-{Classification}`.
   - Asserts provenance schema v1 structure, mandatory fields, and typed serialization.
   - Asserts `scripts/package-android-aab.ps1` and `scripts/validate-android-aab.ps1` are thin wrappers delegating to `MathFirst.ReleaseTool`.

3. **Authoritative Offline AAB Validation Invariants (`AndroidAabValidationTests`)**:
   - Asserts `AndroidAabValidator` rejects missing AAB/provenance files, malformed SHAs, malformed provenance JSON, schema version != 1, file name / size / hash mismatches, expected/commit SHA mismatches, dirty working trees, non-Release configurations, non-net11.0-android37.0 frameworks, incorrect SDK versions, and application ID mismatches.
   - Asserts `bundletool validate` failure rejection.
   - Asserts binary manifest validation: rejects wrong package ID, mismatched version name/code, min SDK != 24, target SDK != 37, `debuggable="true"`, declared `INTERNET` or `ACCESS_NETWORK_STATE`, `allowBackup != true`, or invalid backup rule resource references.
   - Asserts resource validation: rejects missing backup XML resources in bundle table or archive (`backup_rules.xml`, `xml-v28/backup_rules.xml`, `data_extraction_rules.xml`).
   - Asserts DEX bytecode validation: rejects missing DEX entries or `dexdump -f` execution failures.
   - Asserts `JarSignatureInspector` accepts valid Android self-signed signatures with standard trust/timestamp warnings; rejects exit code != 0, unsigned jars, or unconfirmed verification.
   - Asserts certificate extraction via `keytool`: rejects zero signers, handles certificate chains by extracting the leaf certificate SHA-256, rejects multiple independent signers, rejects malformed signer blocks.
   - Asserts profile-specific signer policies: `SourceCandidate` accepts development/debug signing (non-distributable); `Distributable` rejects Android Debug signers, rejects signer fingerprint mismatches, accepts valid release signers matching expected SHA-256, and rejects expired certificates.
   - Asserts packaging integration fails and promotes nothing when validation fails.

### Verification Evidence & Lifecycle Boundary

- **Targeted Test Suites**:
  - `AndroidPackagingContractTests`
  - `AabPackagingScriptValidationTests`
  - `AndroidAabValidationTests`
- **Delivery Status**: Merged into `main` via PR #17 at commit `e1a0ae5a4a557f434f29ae04b7f8bcd32f3d2d88`.
- **Compilation**: Android and Windows Release builds compile with 0 warnings and 0 errors.
- **Evidence Boundary**: Automated tests in `MathFirst.Core.Tests` execute against synthetic fixtures, mocked tool runners, and isolated temporary directories.

---

## 13. MF-SET-001 Practice Configuration, Visibility, Timer, and Persistence Contracts

MF-SET-001 permanent regression coverage validates the final practice-configuration behavior across `MathFirst.Core.Tests`:

1. **Answer Entry Reliability & Fact-Instance Input Reset**:
   - Partial multi-digit input such as `2` for `7 + 4 = 11` remains editable and creates no premature Incorrect attempt.
   - Backspace correction works, a complete answer submits once, single-digit correct answers retain immediate auto-submit, and every newly generated problem starts with an empty input field.
   - Fact-instance lifecycle tracking (`FactInstanceRevision` on `TrainingSession` and DOM element keying via `_inputRenderVersion` in `Home.razor`) guarantees that new problems always begin with clean empty buffers while the active exercise retains partial input across transient UI interactions.

2. **Operation Configuration, Onboarding, and HUD Visibility**:
   - All four controls remain visible in Settings and Onboarding; all operations default enabled; valid one-, two-, three-, and four-operation subsets persist; the last enabled operation cannot be disabled; and corrupt all-false state falls back to all four.
   - Enabled operations are both selection and display filters. One, two, three, and four enabled operations produce the corresponding number of HUD indicators; disabled operations retain all learner state. Returning learners with existing progress view a progress overview on the readiness gate. *(Superseded for Curriculum-managed practice by [§40](#40-issue-122-simplified-gameplay-hud-player-levelxp-and-arithmetic-stage-strip): the HUD there shows the curriculum-unlocked operations; this filter now applies to Custom Practice only.)*
   - Settings changes preserve the displayed question, update the HUD on return, and apply to the next generated question.
   - The developer Statistics / Diagnostics section is absent from Settings while the operation HUD remains. Learner attempts, FSRS data, progression, and item state are not deleted.

3. **Enabled-Subset Scheduling and Evidence**:
   - `AdaptivePracticeSelector` schedules index $(P - 1) \bmod k$ and per-operation ordinal $\lfloor(P - 1) / k\rfloor + 1$ from the enabled list.
   - `PracticeSelectionEvidence` is bound to both operation and prospective Practice Position. Cached evidence cannot change the scheduled operation or satisfy a different operation/position.
   - Required scheduled-operation evidence loads asynchronously on demand. Disabled-operation evidence prefetch is best effort; its failure cannot block enabled practice. No arbitrary wrong-operation fallback is permitted.

4. **Schedule-Agnostic SQLite Persistence and Exactly-Once Recovery**:
   - Single-, two-, and three-operation long-running sessions persist without reconstructing a fixed four-operation rotation.
   - Validation covers Practice Position monotonicity, attempt/progression consistency, canonical fact identity and result, answer/outcome consistency, item and FSRS transitions, canonical four-entry `OperationProgression`, attempted-operation mutation boundaries, band progression, revision conflicts, duplicate positions, transaction atomicity, and idempotency.
   - Durable commit failure remains distinct from post-write next-exercise evidence/preparation failure. English uses “Progress could not be saved.” versus “Next exercise could not be loaded.”; German uses “Fortschritt konnte nicht gespeichert werden.” versus “Nächste Aufgabe konnte nicht geladen werden.”; Russian equivalents have localization coverage.
   - Recovery after a successful durable write cannot duplicate attempt history, Practice Position, item state, FSRS repetitions, or store revision; it prepares the required next-exercise evidence and resumes.

5. **Practice Time, Active Latency, and Timer Lifecycle**:
   - Standard leaves the adaptive deadline unchanged; 30 s, 45 s, and 60 s apply $\max(\text{adaptive deadline}, \text{configured floor})$ without changing easy/fluency thresholds, FSRS rating semantics, or raw active latency.
   - Manual Pause and Settings freeze elapsed and remaining time, suppress timeout while inactive, and resume the same question with its remaining time.
   - Same-process background/foreground preserves remaining time behind the resume gate. A cold process restart begins the in-flight timer fresh while retaining preferences and learner progress.
   - Only active answering time feeds learning evaluation and persisted attempt metrics. In-flight elapsed/remaining time and pause/active segment timestamps are not persisted.

6. **Reset, Check-In, and Localization Contracts**:
   - Reset Learning Progress preserves enabled-operation and Practice Time preferences; Restore Default Settings restores all four operations and Standard time while preserving learner progress; Full Local Reset performs both resets.
   - Session check-in every 20 accepted attempts accurately reports completed count, correct count, stage progressions, and median latency of correct attempts only.
   - English, German, and Russian remain in parity. Exactly 20 unique Diagnostics keys were removed (60 dictionary entries); `Diagnostics_Group_Learning` historically remained for the Home HUD accessible group label under MF-SET-001 until replaced with learner-facing `Training_OperationProgressGroupAriaLabel` in MF-UX-007.

### Reviewed Focused Test Evidence

- `PracticeVisibilityAndTimerLifecycleTests`: 13 passed
- `PolicyAndLocalizationTests`: 48 passed
- `RuntimePersistenceRegressionTests`: 8 passed
- `StaleSelectionEvidenceRemediationTests`: 9 passed
- `SqliteEnabledSubsetPersistenceTests`: 9 passed
- `SubmissionIntegrityAndPublishBoundaryTests`: 19 passed
- `PersistenceRecoveryAndLifecycleTests`: 8 passed
- `AnswerEntryReliabilityTests`: 10 passed
- `OnboardingAndProgressFeedbackTests`: 12 passed
- `PracticeConfigurationTests`: 38 passed
- `AdaptivePaceRuntimeTests`: 66 passed
- `ResetWorkflowTests`: 5 passed
- `AndroidLifecycleTimerTests`: 11 passed

### Final Reviewed Baseline and Evidence Boundary

- **Final Implementation HEAD**: `f453501412b7c9fce39356a0837a5b862d6221fd` (across 10 commits).
- **Full Core Test Suite**: 1037 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Compilation**: Windows Release 0 warnings / 0 errors; Android Release 0 warnings / 0 errors.
- **Independent Review**: `REVIEW_PASS` (Implementation Readiness: YES).
- **Android Validation Artifact**: `MathFirst-MF-SET-001-f453501-debug.apk`, SHA-256 `97f85e448d078e46d813aa1244e49b95933e51e1c9d64732faf3a614ae31db12`, provenance `f453501412b7c9fce39356a0837a5b862d6221fd`, package ID `com.tachiguro.mathfirst`, versionCode 1, versionName 1.0. It is an installable Debug validation APK, not a production Google Play AAB or release artifact.
- **Manual Physical Android Device Validation**: User confirmed successful physical device validation:
  - New exercise input reset: newly generated problems always start with clean empty buffers.
  - Same exercise partial input retention: partial input is preserved across transient UI interactions.
  - Settings/timer lifecycle: opening Settings pauses the active timer; returning resumes with same remaining time.
  - Onboarding operation choice: operation selection works during initial setup and subsequent Settings.
  - Returning progress presentation: preserved learner progress and HUD indicators display accurately for returning learners.
  - SessionCheckIn: 20-attempt summaries compute correct count and median correct latency accurately.
- **Lifecycle**: `DOCUMENT_ONLY`; the next successful lifecycle is `COMMIT_ONLY`.
- **Evidence Boundary**: Automated tests in `MathFirst.Core.Tests` execute against synthetic fixtures and isolated environments. Manual verification on physical device confirmed UI/runtime invariants. No production AAB, signing, Google Play upload, distribution, or release is implied.

---

## 14. MF-REL-002 Tester Distribution and Release Hardening Contracts

MF-REL-002 extends the offline release-tool contract while preserving the existing ArtifactId, Android artifact hierarchy, signing architecture, and validator implementation.

1. **Tester Evidence Generation (`TesterDistributionValidationTests`)**:
   - Verifies ValidationReceipt Schema v1, stable string serialization for `SourceCandidate` / `Distributable` and `ValidatorApproved`, absence of a `checks` property, fixed UTC timestamps, exact AAB/provenance hash binding, signer evidence, and profile-specific distributable state.
   - Verifies deterministic tester README boundaries and exact four-entry `SHA256SUMS` formatting: known filenames only, no duplicates, ordinal order, lowercase SHA-256, two-space delimiter, LF-only content, and one final LF.
   - Verifies evidence-only `ArtifactWorkspace` promotion rejects incomplete, extra, malformed, mismatched, reparse-point, overwrite, or incorrectly classified staged evidence before the atomic directory move.

2. **Packaging Integration Contract Migration (`AndroidAabValidationTests`)**:
   - Successful `SourceCandidate` and `Distributable` packaging scenarios now require exactly five promoted files: the signed `<ArtifactId>.aab`, provenance JSON, validation receipt JSON, `TESTER_README.md`, and `SHA256SUMS`.
   - The unsigned `com.tachiguro.mathfirst.aab` publish intermediate remains explicitly excluded.
   - Synthetic packaging fixtures use a representative attached non-`main` branch and no longer encode the historical MF-REL-001 branch name.

3. **Release Profile Characterization (`ReleaseProfileContractTests`)**:
   - Characterizes the already-correct Windows project contract: `WindowsPackageType == None`, Windows `SupportedOSPlatformVersion == 10.0.17763.0`, and Windows `TargetPlatformMinVersion == 10.0.17763.0`.
   - This is characterization coverage, not a manufactured RED behavioral slice; the project configuration is unchanged.

4. **TDD and Evidence Boundary**:
   - Genuine RED -> GREEN slices cover the generalized clean attached non-`main` SourceCandidate policy, evidence generation/promotion, and `AndroidPackageCommand` integration. The Windows project assertions characterize existing behavior.
   - All automated coverage is offline and uses synthetic bundle bytes, mocked external tool processes, fixed timestamps where receipt content is asserted, and isolated temporary directories. It does not execute real packaging, production signing, upload, distribution, installation, ADB, emulator/device work, or manual verification.

Focused MF-REL-002 validation can be run with:

```powershell
dotnet test tests/MathFirst.Core.Tests/MathFirst.Core.Tests.csproj -c Release --filter "FullyQualifiedName~AabPackagingScriptValidationTests|FullyQualifiedName~TesterDistributionValidationTests|FullyQualifiedName~ReleaseProfileContractTests|FullyQualifiedName~AndroidAabValidationTests"
```

---

## 15. Forensic Remediation: Fact Eligibility Invariant and Startup Recovery Contracts

The forensic remediation following native V1 candidate rejection (`REAL_DEVICE_VERIFICATION_FAILED`) establishes permanent regression and evidence coverage for the Practice Fact Eligibility Invariant ($\text{owner}_O(F) \le B$) and session startup resilience across `MathFirst.Core.Tests`:

1. **Practice Fact Eligibility Regression Coverage (`FactEligibilityRegressionTests`)**:
   - **Concrete $2 \times 8$ Multiplication Regression**: Verifies that `mul:2*8` (owned by BandIndex 7, `MUL-D08`) is strictly excluded from `Due`, `Maintenance`, `Early Review`, and `Remediation` selection at Stage 2 (`MUL-D02`, BandIndex 1) and Stage 3 (`MUL-D03`, BandIndex 2), but becomes eligible when progression reaches BandIndex 7.
   - **Universal 4-Operation Scope**: Verifies curriculum-bounded eligibility across Addition (tens facts vs dense band 0), Subtraction (inverse facts vs triangular band 0), Multiplication, and Division (large divisors vs band 1).
   - **Candidate-Window Anti-Poisoning & Starvation Defense**: Verifies that `SqliteLearnerStore.ReadCandidatesAsync` streams rows and applies `IsEligible` before window truncation, ensuring eligible reviews are discovered and returned even when preceded in FSRS due order by 70+ ineligible future due facts.
   - **Snapshot Fallback Parity**: Verifies that `PracticeSelectionEvidence.FromSnapshot` filters item states by `IsEligible` with identical candidate output as the SQLite streaming query.
   - **Selector Pure Defense**: Verifies that `AdaptivePracticeSelector.SelectTargetFact` defensively filters all semantic review pools against current `progression.BandIndex`, preventing future-fact presentation even if malformed evidence is injected.
   - **Persistence Gate Defense**: Verifies that `SqliteLearnerStore.ValidateNewAcceptedSubmission` validates `IsEligible(attempt.FactId, storedBandIndex)` before writing, throwing `InvalidOperationException` and rolling back attempts for future locked, malformed, or cross-operation facts (`PersistenceResult.InvalidSubmission`).
   - **Migration Stale-State Dormancy**: Verifies that Schema V4 $\to$ V5 $\to$ V6 migrations preserve historical future-band rows losslessly, while queries keep them dormant until progression unlocks their band.
   - **Band Unlock Transition**: Verifies that advancing progression immediately activates dormant historical facts for review with their prior FSRS intervals intact.
   - **Long-Run Deterministic Simulation**: 500-step continuous practice simulations across all 4 operations verify that 100% of presented `CurrentFact` instances satisfy $\text{owner}_O(F) \le \text{BandIndex}_O$ at the exact moment of presentation.

2. **Startup Initialization & Recovery Coverage (`StartupRecoveryRegressionTests`)**:
   - **Fail-Closed Initialization**: Verifies that store initialization or evidence loading failure leaves `TrainingSession.IsInitialized == false`.
   - **Safe UI Rendering Without `CurrentFact`**: Verifies that `Home.razor` catches initialization exceptions and renders a dedicated startup error boundary (`_startupFailed`) without evaluating `Session.CurrentFact`, `LastEvaluation`, or `LastPersistenceResult`, avoiding `NullReferenceException`.
   - **Non-Destructive Retry**: Verifies that activating retry re-invokes `Session.InitializeAsync` cleanly, produces a valid `CurrentFact` upon transient failure recovery, transitions to `InitialReadyGate`, and never deletes or resets learner progress.
   - **Dormancy Across Restart**: Verifies that application restart preserves stored learner state and maintains the fact eligibility invariant.

### Verified Automated Test Evidence (Remediation Task 8 Baseline)

- **Full Core Automated Suite**: 1169 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Targeted Suite Breakdown**:
  - `FactEligibilityRegressionTests`: 23 passed
  - `StartupRecoveryRegressionTests`: 6 passed
  - `LongRunIndependentProgressionTests`: 7 passed
  - `AcquisitionOwnershipResolverTests`: 18 passed
  - `DeterministicSelectorTerminalLivenessTests`: 11 passed

### Evidence Boundary Principles
- This automated evidence establishes domain, application, and persistence invariant conformance in `MathFirst.Core.Tests` using synthetic fixtures and isolated temporary databases.
- It is Core automated regression evidence only. It does **not** claim execution of the post-remediation `FULL_VALIDATION` lifecycle.
- It does **not** claim that release builds for Android or Windows were recompiled or validated following remediation.
- It does **not** claim that physical-device remediation verification has occurred.

---

## 16. MF-UX-005 Repeatable Tester Artifact / APK Workflow Contracts (Historical Automated Evidence)

MF-UX-005 establishes a dedicated, repeatable Tester APK workflow enabling local packaging, offline validation, and atomic evidence promotion of installable Android APKs alongside the existing AAB release pipeline across automated test suites in `MathFirst.Core.Tests`:

1. **Tester APK Packaging Policy & Configuration Contracts (`TesterApkPackagingContractTests`)**:
   - Asserts `ReleaseProfile.Tester` enforces `ApplicationId = com.tachiguro.mathfirst.tester`, `BuildClassification = Tester`, `MathFirstSourceCommit = <SHA>`, `Configuration = Release`, `TargetFramework = net11.0-android37.0`, and `AndroidKeyStore = false`.
   - Asserts branch policy accepts any clean attached non-`main` branch or clean synchronized `main`, requiring exact full 40-character commit SHA matching `HEAD`.
   - Asserts CLI rejects release keystore signing parameters (`--keystore-path`, `--key-alias`, `--store-pass-file`, `--key-pass-file`, `--expected-signer-sha256`) when packaging with `--profile Tester`.
   - Asserts deterministic artifact naming: `MathFirst-Tester-v{DisplayVersion}-b{BuildNumber}-{ShortCommit}-tester.apk`.
   - Asserts deterministic destination routing: `artifacts/android/tester/<ArtifactId>/`.

2. **Authoritative Offline APK Validation Contracts (`AndroidApkValidationTests`)**:
   - Asserts `AndroidApkValidator` enforces structural, manifest, bytecode, and cryptographic signature constraints on `.apk` packages.
   - Asserts invocation of `apksigner verify --verbose --print-certs` (strictly rejecting `jarsigner` for APK validation) to verify APK signature schemes (v1/v2/v3/v4), extract leaf X.509 certificate fingerprints, verify development-debug certificate classification, and enforce the exactly-one-signer policy.
   - Asserts binary manifest inspection via `aapt2 dump xmltree`: package name equals `com.tachiguro.mathfirst.tester`, version code/name match provenance, minimum SDK is 24, target SDK is 36, `android:debuggable != "true"`, and backup rules are correctly wired (`backup_rules.xml`, `xml-v28/backup_rules.xml`, `data_extraction_rules.xml`).
   - Asserts zero network permissions: strictly rejects packages containing `android.permission.INTERNET` or `android.permission.ACCESS_NETWORK_STATE`.
   - Asserts DEX bytecode validation: extracts `.dex` payloads and runs `dexdump -f`.
   - Asserts provenance matching: verifies Schema Version 1, recomputes exact SHA-256 hash and byte size of the `.apk`, and checks build/source metadata consistency.

3. **Tester Evidence Generation and Promotion Contracts (`TesterApkArtifactEvidenceTests`)**:
   - Asserts ValidationReceipt Schema v1 serialization with `profile: "Tester"`, `status: "ValidatorApproved"`, `isDistributable: false`, exact artifact SHA-256, staged provenance SHA-256, signer certificate SHA-256, and signer classification `development-debug`.
   - Asserts deterministic `TESTER_README.md` generation documenting tester distribution boundaries, development-debug signing update invariants, and coexistence with production apps.
   - Asserts profile-aware `SHA256SUMS` generation containing exactly four ordinally sorted entries for the `.apk`, provenance JSON, validation receipt JSON, and tester README (lowercase SHA-256, two-space delimiter, LF endings).
   - Asserts atomic directory promotion (`Directory.Move`) to `artifacts/android/tester/<ArtifactId>/` requiring exactly five promoted files and cleaning up staging directories.

4. **Tester APK Workflow Integration Contracts (`TesterApkWorkflowIntegrationTests`)**:
   - Asserts `AndroidPackageCommand` handles `--profile Tester` end-to-end: evaluating MSBuild properties, executing `dotnet publish`, writing provenance, validating the staged APK, generating evidence files, and promoting the five-file directory atomically.
   - Asserts fail-closed behavior on build failure, manifest violation, unsigned APK, signature verification error, provenance mismatch, or destination collision.
   - Asserts `scripts/package-android-tester-apk.ps1` and `scripts/validate-android-apk.ps1` are thin wrappers delegating to `MathFirst.ReleaseTool`.

### Historical Verified Automated Test Evidence (Tester APK Workflow Baseline)

- **Full Core Automated Suite**: 1462 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Targeted Suite Breakdown**:
  - `TesterApkPackagingContractTests`: 19 passed
  - `AndroidApkValidationTests`: 42 passed
  - `TesterApkArtifactEvidenceTests`: 16 passed
  - `TesterApkWorkflowIntegrationTests`: 15 passed
  - `AndroidPackagingContractTests`: 18 passed
  - `AabPackagingScriptValidationTests`: 23 passed
  - `AndroidAabValidationTests`: 48 passed

### Evidence Boundary Principles
- All automated testing executes against synthetic packages, mocked tool processes, and isolated temporary filesystems.
- It does **not** claim real packaging execution during tests.
- It does **not** claim physical APK installation, ADB interaction, emulator testing, or device validation.
- Full validation (`FULL_VALIDATION`), production packaging, and Google Play publication remain separate authorized lifecycle stages.

---

## 17. MF-UX-005 Release Size Hygiene and Timer Remediation (Historical Automated Evidence)

These results belong to their respective completed changes. They are not a new `FULL_VALIDATION` run for a later production candidate.

### PR #37 — Release Bootstrap Source-Map Exclusion

- `AndroidPackagingContractTests`: 9/9 passed in Release configuration.
- Full `MathFirst.Core.Tests` Release suite: 1463/1463 passed.
- The contract verifies the Release-only `Content Remove` rule for `wwwroot\lib\bootstrap\dist\css\bootstrap.min.css.map` while retaining the runtime Bootstrap CSS.

### PR #38 — Timer Visual Remediation

- `TeachingLockAndVisualFeedbackTests`: 9/9 passed in Release configuration.
- Full `MathFirst.Core.Tests` Release suite: 1463/1463 passed.
- The contract verifies bold white tabular Timer text with a restrained local dark shadow/contour, no backing pill, and no heavy text stroke while retaining timer rendering isolation and timing behavior.

### Automated Evidence Boundary

- Automated evidence is separate from physical-device observations.
- These historical targeted and full-suite results do not constitute the pending exact-candidate `FULL_VALIDATION` lifecycle.
- They do not establish production packaging, signing, release-grade physical validation, or Google Play readiness.

---

## 18. MF-UX-005 Timer-Specific Physical Evidence

The physical target for this bounded `TEST_ONLY` run was a Samsung SM-S948B running Android 16 on arm64-v8a. No One UI version was recorded.

Verified observations:

- Replacement Tester APK installation succeeded.
- Existing app and learner data were preserved.
- The Timer backing pill was absent.
- White Timer digits and restrained dark local contrast were visible.
- Timer centering was preserved.
- Light-theme Timer presentation was checked.
- Dark-theme Timer presentation was checked.
- No Time Pressure retained a visible elapsed count-up Timer presentation.
- The user explicitly accepted the Timer result.

### Physical Evidence Boundary

- This evidence is limited to the Timer-specific run above.
- It is not final production-candidate certification and does not replace `FULL_VALIDATION`, production packaging/signing, or final release-grade physical validation.

---

## 19. MF-UX-006 Privacy, Copy, and Localization Hardening Contracts & Full Validation Evidence

MF-UX-006 contract coverage validates localization string integrity, reset copy semantics, offline in-app privacy navigation, zero-network permissions, and static multilingual host fallback across automated test suites in `MathFirst.Core.Tests`:

1. **Reset Copy & Objective Localization Contracts (`PolicyAndLocalizationTests`)**:
   - Asserts Restore Default Settings copy across English, German, and Russian explicitly specifies PC numpad (`Keypad_Numpad`) default layout restoration.
   - Asserts Russian haptic feedback confirmation format string avoids duplicate period punctuation.
   - Asserts Russian operation progress HUD accessibility label uses learner-facing progression terminology (`Стадия прогресса`).
   - Asserts English, German, and Russian localization key parity and placeholder format token consistency across all dictionary entries.

2. **In-App Privacy Surface & Navigation Contracts (`PolicyAndLocalizationTests`, `AppBackNavigationTests`)**:
   - Asserts presence and structure of dedicated `/privacy` Blazor route with complete EN/DE/RU key coverage across Overview, No Remote Collection or Sharing, Local Storage and Device Transfer, Removing Local Data, and Contact sections.
   - Asserts total absence of remote network fetch primitives, external HTTP links, or third-party tracking references in the privacy surface.
   - Asserts Settings privacy entry point and navigation action contract.
   - Asserts `IAppBackNavigationCoordinator` integration handling system Back from `/privacy` to `/settings`.

3. **Android Zero-Network & Release Packaging Regression (`AndroidPackagingContractTests`)**:
   - Asserts continuous absence of `android.permission.INTERNET` and `android.permission.ACCESS_NETWORK_STATE` permissions in `AndroidManifest.xml`.
   - Asserts backup and data extraction rules remain restrictive and conformant to ADR-0006.

4. **Static Fatal Host Fallback Contracts (`NativeVisualIdentityContractTests`, `StartupWhiteFlashTests`)**:
   - Asserts `src/MathFirst.App/wwwroot/index.html` static fatal host fallback contains language-neutral error title and static reload links in English (`Reload`), German (`Neu laden`), and Russian (`Перезагрузить`).
   - Asserts fallback operates purely via static HTML markup without runtime localization or Blazor dependencies.
   - Asserts preservation of brand-green startup background handoff (`#176B4D`) and dark mode first-paint styles.

### Historical Slice-Level Test Evidence

- **Slice 1 (Objective Localization & Reset Copy)**:
  - `PolicyAndLocalizationTests`: 54/54 passed
  - Adjacent targeted regression (`OnboardingAndProgressFeedbackTests`, `PracticeVisibilityAndTimerLifecycleTests`): 99/99 passed
- **Slice 2 (Offline Privacy Surface & Back Navigation)**:
  - `PolicyAndLocalizationTests` + `AppBackNavigationTests`: 72/72 passed
  - `AndroidPackagingContractTests`: 9/9 passed
  - Adjacent workflow tests: 64/64 passed
- **Slice 3 (Fatal Host Fallback Hardening)**:
  - `NativeVisualIdentityContractTests`: 5/5 passed
  - `StartupWhiteFlashTests`: 5/5 passed
  - Combined Policy / Back / Android Packaging: 81/81 passed

### Exact-Candidate FULL_VALIDATION Evidence

- **Candidate Commit SHA**: `606158a233d7cface85fa0ef7bd03c2f9ef4f4cb`
- **Validation Result**: `FULL_VALIDATION_PASS`
- **Core Test Suite**: 1476 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`)
- **Windows Release Build**: 0 warnings, 0 errors (`net10.0-windows10.0.19041.0`)
- **Android Release Build**: 0 warnings, 0 errors (`net10.0-android36.0`)
- **NuGet Vulnerability Audit**: 0 vulnerable packages across the solution
- **NuGet Deprecation Audit**: 0 deprecated packages in application/runtime/tooling projects; `MathFirst.Core.Tests` references legacy deprecated `xunit 2.9.3` (NuGet alternative: `xunit.v3`)
- **Repository Markdown Link Integrity**: All relative links valid across 27 inspected Markdown files
- **ADR Registry Integrity**: ADR-0001 through ADR-0007 verified present
- **Candidate Diff & Whitespace Audit**: Clean `git diff --check` against base `60dba236aa38bca138ab583f610c9ff876994b04`
- **Merge Integration**: Merged to `main` via PR #40 at `ae69f4ae27397fc6edf36a23bb671b0410680be1`
- **Tree Hash Identity**: Candidate tree `739fed4c0e9ea3565c096d95ba9d7aca114e76bc` == Merge tree `739fed4c0e9ea3565c096d95ba9d7aca114e76bc`

### Evidence Boundary Principles

- All automated tests run offline against synthetic fixtures, source files, and isolated test environments.
- The merged content is Git-tree-identical to the exact candidate that passed `FULL_VALIDATION`; the merge commit itself was not separately retested.
- Automated tests do **not** prove rendered visual appearance on native devices, native screen-reader accessibility behavior, or physical hardware execution.
- Production packaging, signing, and Google Play publication remain separate authorized lifecycle stages.

---

## 20. MF-STAB-003 Enabled-Subset Scheduling and Current-Fact Reconciliation Contracts

MF-STAB-003 contract, regression, and integration coverage validates independent per-operation role ordinals, durable count reconstruction in Schema V6, and authoritative Settings/current-fact reconciliation across automated test suites in `MathFirst.Core.Tests`:

1. **Exact 26-Addition $\to$ Subtraction-Only Restart Regression (`SqliteEnabledSubsetPersistenceTests`, `AuthorityHardeningAndRecoveryInvariantTests`)**:
   - Asserts that practicing Addition for 26 accepted attempts, disabling Addition in favor of Subtraction only, and restarting the application begins Subtraction at Ordinal 1 (`PracticeSelectionRole.New`), resolving the physical-device release blocker.
   - Asserts that Subtraction introduces valid `sub:0-0` rather than skipping to ordinal 27 or querying non-existent Due/Frontier material.

2. **Per-Operation Role-Cycle Independence & Ordinal Authority (`AuthorityHardeningAndRecoveryInvariantTests`, `IndependentSelectorTests`, `DeterministicSelectorTerminalLivenessTests`)**:
   - Asserts `AdaptivePracticeSelector` requires explicit positive `ScheduledOperationAttemptOrdinal` in `PracticeSelectionContext` and resolves requested roles exclusively via $\text{AcceptedAttemptCount}(O) + 1$.
   - Asserts the 10-slot role cycle: 1 New, 2 Due, 3 New, 4 Maintenance, 5 Frontier, 6 New, 7 Due, 8 New, 9 Due, 10 Frontier, mapping $i = (\text{ordinal} - 1) \bmod 10$ to `New` at $\{0, 2, 5, 7\}$, `Due` at $\{1, 6, 8\}$, `Maintenance` at $\{3\}$, `Frontier` at $\{4, 9\}$.
   - Asserts elimination of the legacy global fallback formula based on `ProspectivePracticePosition`.
   - Asserts independent role-cycle progression across all four operations without cross-operation coupling.
   - Asserts strict authority boundaries: `AcceptedAttemptCount(O)` is authoritative strictly for that operation's role ordinal, while global `PracticePosition` governs attempt ordering, permutation bag scheduling, FSRS virtual time, and persistence validation. Existing coverage, pace, fluency, progression, and item-state authorities remain untouched.

3. **Durable Count Reconstruction & Schema V6 Preservation (`SqliteLearnerStore`, `LearnerSnapshot`, `AuthorityHardeningAndRecoveryInvariantTests`)**:
   - Asserts `AcceptedAttemptCount(O)` is reconstructed from `SUM(item_learning_state.total_attempts WHERE operation = O)`.
   - Asserts Schema V6 persistence format is preserved without schema migration or redundant counter columns.
   - Asserts fail-closed behavior on null snapshot counts or empty item states with non-zero total attempts.
   - Asserts open-ended arithmetic support and `Int32` checked arithmetic safety without artificial ~400-fact catalog caps.

4. **Persistence Invariants & Recovery Safety (`AuthorityHardeningAndRecoveryInvariantTests`)**:
   - **Exact-Once Commit Increment**: Successful persistence commits increment operation attempt counts by exactly 1.
   - **Duplicate Replay Idempotency**: Replaying an already-committed `SubmissionId` returns success without incrementing attempt counts.
   - **Persistence Failure Rollback**: Failed database writes do not mutate in-memory attempt counts.
   - **Revision-Conflict Recovery**: Store revision conflicts trigger clean reload of authoritative attempt counts from SQLite.
   - **Reset Invariants**: `Reset Learning Progress` produces zero attempt counts across all operations; `Full Local Reset` clears counts and restores default preferences.
   - **Subset Continuity**: Disabling and subsequently re-enabling an operation preserves all attempt history, item strength, FSRS state, and attempt counts.
   - **Global FSRS Time Preservation**: Global `PracticePosition` advances monotonically across subset configurations without losing virtual time alignment.

5. **Authoritative Settings & Current-Fact Reconciliation (`PracticeConfigurationReconciliationTests`)**:
   - **Zero-Mutation Replacement (Case A / Case C)**: When an unsubmitted fact becomes invalid (operation disabled or fact ineligible), `TrainingSession.ReconcilePracticeConfigurationAsync` discards the fact and immediately prepares a valid replacement for the same prospective global `PracticePosition`. Discarding creates zero attempt records, no timeout, no score mutation, no FSRS card mutation, no progression increment, and no attempt-count mutation.
   - **Retained Valid Fact (Case B)**: When an unsubmitted fact remains enabled and eligible, reconciliation preserves its exact identity, `FactInstanceRevision`, partial answer input (`CurrentAnswerInput`), and remaining paused timer deadline.
   - **Accepted-Feedback Deferral**: When an answer has been accepted and the session is in `CorrectFeedback`, `IncorrectFeedback`, `TimeoutFeedback`, `TeachingIntervention`, or `SessionCheckIn`, reconciliation defers next-fact preparation until explicit feedback dismissal, preserving accepted learner state.
   - **Evidence Cache Invalidation**: Reconciliation clears cached evidence for disabled operations and reloads required evidence asynchronously.
   - **Awaited Navigation & Recovery**: `Settings.razor` awaits session reconciliation before navigation; failure surfaces a recoverable error while preserving persisted preferences for retry or restart.
   - **Subset Coverage**: Validates single-, two-, three-, and four-operation configurations.

### Reviewed Test Suite Evidence (MF-STAB-003 Task Branch Baseline)

- **Full Core Test Suite**: 1,516 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Targeted Suite Breakdown**:
  - `AuthorityHardeningAndRecoveryInvariantTests`: 20 passed
  - `PracticeConfigurationReconciliationTests`: 19 passed
  - `SqliteEnabledSubsetPersistenceTests`: 14 passed
  - `StartupRecoveryRegressionTests`: 14 passed
  - `IndependentSelectorTests`: 8 passed
  - `DeterministicOperationSchedulerTests`: 18 passed
  - `DeterministicSelectorTerminalLivenessTests`: 10 passed
  - `StaleSelectionEvidenceRemediationTests`: 10 passed
  - `PolicyAndLocalizationTests`: 56 passed

### Evidence Boundary Principles

- Automated test suites execute offline against synthetic fixtures and temporary SQLite databases.
- The 1,516 passing tests represent verified implementation on task branch `feat/mf-stab-003-enabled-subset-scheduling-current-fact-reconciliation` during `REVIEW_ONLY` and do not claim execution of the pending exact-candidate `FULL_VALIDATION` lifecycle.
- Automated tests do not constitute physical hardware revalidation (Steps 30/31).

---

## 21. MF-LEARN-004 Guided Four-Operation Number-Space Gate Contracts & Test Evidence

MF-LEARN-004 contract, regression, persistence, and session integration coverage validates the cross-operation number-space gate, streaming candidate anti-poisoning in SQLite, and dynamic practice-configuration reconciliation across 1,590 automated tests in `MathFirst.Core.Tests`:

1. **Guided Mode vs. Custom Mode Gate Invariants (`GuidedNumberSpaceGateTests`, `GuidedNumberSpaceSelectionTests`)**:
   - Asserts Guided Mode is active if and only if all four operations are enabled (`Addition`, `Subtraction`, `Multiplication`, `Division`).
   - Asserts Custom Mode is active whenever any other valid subset is selected (e.g. Multiplication + Division, Multiplication only, Addition + Subtraction); cross-operation gating is inactive and operations advance without an Addition ceiling.
   - Asserts the Addition Ceiling formula calculates the maximum represented number across all facts in the complete unlocked canonical Addition curriculum prefix ($b \in [0, B_{\text{ADD}}]$):
     $$\text{AdditionCeiling} = \max_{b \in [0, B_{\text{ADD}}]} \left( \max_{F \in \text{Frontier}(b)} \left( \max(F.\text{LeftOperand}, F.\text{RightOperand}, F.\text{CorrectResult}) \right) \right)$$
   - Asserts Multiplication presentation eligibility: presentable in Guided Mode iff $\text{owner}_{\text{MUL}}(F) \le B_{\text{MUL}}$ AND $F.\text{CorrectResult} \le \text{AdditionCeiling}$.
   - Asserts Division presentation eligibility: presentable in Guided Mode iff $\text{owner}_{\text{DIV}}(F) \le B_{\text{DIV}}$ AND $F.\text{LeftOperand} \le \text{AdditionCeiling}$ (dividend is the total quantity partitioned).
   - Asserts Addition establishes the ceiling and is not cross-operation gated; Subtraction operates in the same elementary number space and is not cross-operation gated.
   - Asserts pure domain factory projection `PracticeSelectionEvidence.ForGuidedNumberSpace(...)` filters in-memory review candidate pools and unmaterialized frontier facts without mutating durable state.

2. **Candidate Streaming Anti-Poisoning & State Preservation (`GuidedNumberSpacePersistenceTests`)**:
   - Asserts `SqliteLearnerStore.ReadCandidateRowsAsync` applies the `isEligible` predicate directly during row streaming before candidate buffer capping (64 rows per semantic pool), guaranteeing that eligible reviews are never starved or displaced by preceding ineligible future or gated facts.
   - Asserts snapshot fallback `PracticeSelectionEvidence.FromSnapshot` applies identical eligibility filtering.
   - Asserts that gated facts remain dormant in SQLite storage with full attempt history, item learning states, and FSRS intervals preserved losslessly; advancing the Addition ceiling or switching to Custom Mode dynamically unlocks them.
   - Asserts `SqliteLearnerStore.ValidateNewAcceptedSubmission` enforces presentation eligibility at persistence commit time (`PersistenceResult.InvalidSubmission`).

3. **Session Lifecycle, UI Interaction Deferral & Settings Reconciliation (`GuidedNumberSpaceSessionTests`)**:
   - Asserts `TrainingSession.ReconcilePracticeConfigurationAsync` discards an unsubmitted active problem that becomes Guided-ineligible upon Settings modification, preparing a valid replacement at the same prospective practice position with zero learning mutations (no score change, no timeout, no FSRS update, no position increment).
   - Asserts valid problems preserve partial answer buffer input and remaining paused timer deadline across Settings visits.
   - Asserts interaction-state deferral: when an answer is submitted and the session is in a feedback or intervention state (`CorrectFeedback`, `IncorrectFeedback`, `TimeoutFeedback`, `TeachingIntervention`, `SessionCheckIn`), reconciliation defers next-fact replacement until explicit feedback dismissal.
   - Asserts that gated facts in remediation (`NeedsRemediation == true`) or due status are closed to presentation until unlocked by Addition progress.
   - Asserts restart and crash recovery re-evaluates the Guided Gate from durable state without ephemeral session leaks.

4. **Integration Simulation Coverage & Test-Helper Maintenance (`GuidedNumberSpaceSessionTests`, `BoundedSelectionIntegrationTests`)**:
   - Validates end-to-end multi-step simulations across diverse learner behaviors:
     - Guided all-four / 100 correct simulation: Multiplication and Division progress in lockstep as Addition unlocks expanding number spaces.
     - Guided Addition always wrong: Multiplication and Division remain strictly capped at the initial Addition ceiling (e.g. Addition ceiling 2; Multiplication presents only $1 \times 1 = 1$, $1 \times 2 = 2$, $2 \times 1 = 2$; Division presents only $1 \div 1 = 1$, $2 \div 1 = 2$, $2 \div 2 = 1$; higher facts like $2 \times 2 = 4$ or $4 \div 2 = 2$ cannot be presented).
     - Guided Addition 50% mixed errors / slow progression.
     - Custom Mode (Multiplication + Division only / 100 correct): Multiplicative operations advance freely without an Addition ceiling gate.
   - Corrected test helper in `BoundedSelectionIntegrationTests.cs` to resolve requested roles via per-operation attempt ordinals ($\text{AcceptedAttemptCount}(O) + 1$) rather than legacy global practice position, aligning tests with the authoritative scheduling architecture.

### Reviewed Test Suite Evidence (MF-LEARN-004 Task Branch Baseline)

- **Full Core Test Suite**: 1,590 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Targeted MF-LEARN-004 Breakdown (73 new tests)**:
  - `GuidedNumberSpaceGateTests`: 17 passed
  - `GuidedNumberSpaceSelectionTests`: 10 passed
  - `GuidedNumberSpacePersistenceTests`: 17 passed
  - `GuidedNumberSpaceSessionTests`: 29 passed
- **Adjacent Verified Test Suites**:
  - `BoundedSelectionIntegrationTests`: passed
  - `SqliteEnabledSubsetPersistenceTests`: passed
  - `StartupRecoveryRegressionTests`: passed
  - `FinalIntegrationCoverageTests`: passed
  - `LongRunIndependentProgressionTests`: passed

### Evidence Boundary Principles & Downstream Release State

- All 1,590 automated tests execute offline against synthetic fixtures, pure domain models, and temporary SQLite databases.
- Automated tests do not constitute physical hardware revalidation.
- Build 3 (`MathFirst-v1.0-b3-739fed4-release.aab` / `MathFirst-v1.0-b3-739fed4-Distributable-evidence.zip`) is historical evidence; its source tree predates MF-LEARN-004.
- Any future packaging candidate requires `versionCode >= 4`. Build 4 does not exist yet; no release packaging, signing, AAB/APK build, or Google Play upload is claimed.

---

## 22. MF-LEARN-005 Adaptive Practice Balance and Foundational Coverage Contracts & Test Evidence

MF-LEARN-005 contract, unit, integration, persistence, and long-run simulation coverage validates protected New material acquisition, remediation authority preservation, same-operation diversity, and fallback liveness across 1,604 automated tests in `MathFirst.Core.Tests`:

1. **Protected New Acquisition & Remediation Exhaustion Fallback (`IndependentSelectorTests`)**:
   - Asserts that when `requestedRole == PracticeSelectionRole.New` and the active introduction frontier has at least one eligible unmaterialized fact, remediation does *not* preempt New introduction, proceeding through normal New fallback.
   - Asserts remediation-exhaustion fallback: when the New frontier is exhausted (all owned material has been materialized or no eligible unseen candidate exists), an eligible remediation candidate preempts requested New if available.
   - Asserts that for non-New roles (`Due`, `Maintenance`, `Frontier`), remediation precedence is preserved: an eligible remediation candidate preempts the requested role provided spacing $\ge 4$ from previous remediation presentations is satisfied.
   - Asserts that remediation preemption remains subject to the $\ge 4$ attempt spacing constraint across all operational states.

2. **Same-Operation Diversity & Liveness Relaxation (`IndependentSelectorTests`)**:
   - Asserts strict selection tier enforces same-operation diversity: candidate filtering avoids repeating the immediately preceding same-operation `FactId` whenever another viable candidate exists in the candidate set.
   - Asserts liveness relaxation fallback: when the candidate pool contains only the single preceding same-operation fact (or no other viable candidate remains), the selector relaxes the diversity constraint to guarantee selection liveness and prevent deadlocks or unserved positions.

3. **Multi-Operation Sustained-Failure Integration & SQLite Restart (`PracticeBalanceIntegrationTests`)**:
   - Validates multi-operation sustained-failure sessions under Guided Mode:
     - Guided 100% failure on Addition (0% correct) does not trap the session; Addition, Subtraction, Multiplication, and Division progress through their respective balanced cycles without unmaterialized starvation.
     - Guided 100% failure on Multiplication (0% correct) preserves overall session throughput and introduces new foundational facts appropriately.
   - Validates Custom Mode sustained-failure sessions:
     - Custom Mode with 100% failure on Addition (0% correct) maintains balanced selection and introduces new facts across enabled operations.
   - Validates SQLite persistence and restart under struggle:
     - Session state, item learning states, attempts, and scheduler progress persisted to SQLite during sustained struggle recover correctly across engine restart without state corruption, duplicate positions, or lost fact introductions.
   - Validates 500-position deterministic replay asserting identical sequence of `PracticePosition`, `Operation`, `FactId`, and `RequestedRole` across independent runs with identical initial seeds and response profiles.

4. **Long-Run Multi-Operation Failure Matrix Simulations (`PracticeBalanceIntegrationTests`)**:
   - Validates long-run multi-operation scenarios across diverse error profiles:
     - Guided Addition 50% mixed errors / slow progression.
     - Guided Addition 25% mixed errors.
     - Guided all-0% failure across 1,000 attempts: asserts that all 13 initial eligible foundational facts across the four operations were introduced (Addition: 4, Subtraction: 3, Multiplication: 4, Division: 2) despite zero correct answers.
     - Guided all-100% success baseline.
     - Guided alternating 50% mixed performance.
     - Custom Mode Multiplication + Division asymmetric progression.

### Reviewed Test Suite Evidence (MF-LEARN-005 Task Branch Baseline)

- **Full Core Test Suite**: 1,604 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Package-Focused Selector Regression**: 77 passed, 0 failed, 0 skipped (across `AdaptiveReviewStabilizationTests`, `PracticeSequenceDiversityTests`, and `IndependentSelectorTests`).
- **PracticeBalanceIntegrationTests**: 11 passed, 0 failed, 0 skipped (Guided Addition 0%, Guided Multiplication 0%, Custom Addition 0%, SQLite restart under struggle, 500-position deterministic replay, and 6-scenario long-run failure matrix).
- **Package-Relevant Regression Suite**: 201 passed, 0 failed, 0 skipped (across scheduler, selector, gate, persistence, and balance integration suites).

### Evidence Boundary Principles & Downstream Validation State

- All 1,604 automated tests execute offline against synthetic fixtures, pure domain models, and temporary SQLite databases.
- The 1,604 passing tests represented verified implementation on task branch `codex/mf-learn-005-adaptive-practice-balance` during `REVIEW_ONLY` (`REVIEW_APPROVED`).
- MF-LEARN-005 subsequently achieved exact-candidate `FULL_VALIDATION_PASS` (candidate `dd4b1b48f67cbb333f913eb2ec6aa37e895a8ebf`) and was merged to `main` through Pull Request #46 at merge commit `c7fea74554abe01181b7a0e3d3c4e554c48f7d1a`.
- Testing on physical hardware (`Samsung Galaxy S26 Ultra`) remains scheduled for downstream tester APK validation phases.

---

## 23. MF-UX-007 Progress Presentation Cleanup Contracts & Test Evidence

MF-UX-007 localization, semantic structure, responsive styling, and accessibility contracts are validated across 1,605 automated tests in `MathFirst.Core.Tests`:

1. **Progress Localization & Terminology Parity (`PolicyAndLocalizationTests`)**:
   - Asserts exact key and placeholder parity across English, German, and Russian for concise Stage terminology (`Training_ProgressStageDisplay`), full localized Stage descriptions (`Training_OperationProgressStage`), unavailable fallbacks (`Training_OperationProgressUnavailable`), and learner-facing HUD group labeling (`Training_OperationProgressGroupAriaLabel`).
   - Asserts elimination of internal diagnostic jargon ("progression stage", "Fortschrittsstufe", "этап прогресса") in favor of natural learner-facing wording ("Stage", "Stufe", "уровень") consistent with Session Check-In terminology.

2. **Returning Learner Ready Overview Contracts (`OnboardingAndProgressFeedbackTests`, `ResponsiveAndCorrectAnswerFlowTests`)**:
   - Asserts that the progress overview on the initial Ready Gate renders strictly when `Session.PracticeGate == PracticeGateState.InitialReadyGate && Session.HasCompletedPracticeHistory`.
   - Asserts structured semantic list markup (`role="list"`, `role="listitem"`, `aria-label="@progressLabel"`) with dedicated operation symbol, localized name, and Stage display classes (`ready-progress-symbol`, `ready-progress-name`, `ready-progress-stage`).
   - Asserts decorative mathematical glyphs are hidden from assistive technology (`aria-hidden="true"`).
   - Asserts that fresh learners receive no fabricated progress overview.

3. **Active Practice HUD Accessibility & Responsive Contracts (`ResponsiveAndCorrectAnswerFlowTests`)**:
   - Asserts compact visible presentation format (symbol + numeric Stage).
   - Asserts HUD container uses `role="group"` with `aria-label="@Localizer[\"Training_OperationProgressGroupAriaLabel\"]"`, removing internal diagnostic labels.
   - Asserts individual HUD entries provide complete localized context via `aria-label` and native tooltip `title`.
   - Asserts responsive grid rules in CSS for 1, 2, 3, and 4 operations, including 2-column mobile wrapping for 3 and 4 operations on viewports $\le 480\text{ px}$.

### Reviewed Test Suite Evidence (MF-UX-007 Task Branch Baseline)

- **Full Core Test Suite**: 1,605 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Focused Package Review Suite**: 120 passed, 0 failed, 0 skipped (across `PolicyAndLocalizationTests`, `OnboardingAndProgressFeedbackTests`, and `ResponsiveAndCorrectAnswerFlowTests`).
- **Windows Release Build**: Succeeded with 0 warnings and 0 errors (`net10.0-windows10.0.19041.0`).

### Evidence Boundary Principles & Downstream Validation State

- All 1,605 automated tests execute offline against synthetic fixtures, pure domain models, and temporary SQLite databases.
- The 1,605 passing tests represent verified implementation on task branch `codex/mf-ux-007-progress-presentation-cleanup` during `REVIEW_ONLY` (`REVIEW_APPROVED`).
- Automated tests prove semantic source, DOM roles, CSS selectors, and localization strings. They do not prove final candidate `FULL_VALIDATION`, Android Release build for the docs-final candidate, ReleaseTool verification, physical rendering on Samsung Galaxy S26 Ultra, or live screen-reader pronunciation.
- Testing on physical hardware (`Samsung Galaxy S26 Ultra`) remains scheduled for downstream tester APK validation phases.

---

## 24. P2 Direct-to-Practice Startup and Onboarding Removal Contracts & Reviewed Test Evidence

The P2 implementation eliminates the multi-step onboarding wizard and router gate, launching fresh learners directly into active Addition practice while preserving the Initial Ready Gate and progress overview strictly for returning learners with completed practice history. This behavior is covered by automated contract and regression suites in `MathFirst.Core.Tests` and `MathFirst.App`:

1. **Direct-to-Practice Startup Contracts (`DirectToPracticeStartupTests`)**:
   - **Fresh Learner Direct Startup**: Asserts fresh learners (without completed practice history) bypass all onboarding and Initial Ready Gate steps, landing directly in active Practice on `/`.
   - **Addition-Only Initial Preference**: Asserts initial operation preferences default strictly to `[OperationType.Addition]`.
   - **Timing Activation on Surface Interaction**: Asserts active interaction timing begins only after the practice surface mounts and activates.
   - **Returning Learner Gate Preservation**: Asserts returning learners with accepted practice history encounter the Initial Ready Gate and progress overview before practice resumes.

2. **Absence Guards & Production Hygiene**:
   - **`OnboardingHost` Absence**: Asserts complete removal of `OnboardingHost.razor` from the component tree.
   - **Localization Resource Absence**: Asserts removal of all historical `Onboarding_*` string resources across English, German, and Russian dictionaries (`Resources.resx`, `Resources.de.resx`, `Resources.ru.resx`).
   - **CSS Absence**: Asserts complete removal of `.onboarding-host` and related onboarding styles from application stylesheets.
   - **Preference Store API Absence**: Asserts removal of `GetOnboardingCompleted` and `SetOnboardingCompleted` from `IPreferenceStore`, removal of `OnboardingKey` and obsolete preference accessors from `MauiPreferenceStore`, and removal of corresponding members from test doubles.
   - **Router Gate Absence**: Asserts `Routes.razor` contains zero onboarding redirect gates or preference checks.

3. **Reset Lifecycle Contracts (`ResetWorkflowTests`, `DirectToPracticeStartupTests`)**:
   - **Reset Learning Progress**: Clears learner attempt history, item states, FSRS states, and progression while preserving UI preferences; no onboarding state exists.
   - **Reset UI Preferences (Restore Default Settings)**: Restores UI and practice preferences to defaults (Addition only, Standard time, Numpad keypad, System theme, System language, haptics enabled), preserves learner progress/history, and navigates to `/` without onboarding.
   - **Full Local Reset**: Clears all learner progress, restores all preferences to defaults (including Addition only), purges telemetry share cache, clears the persistent installation ID (a later consumer lazily creates a fresh ID through the normal provider lifecycle), and navigates to `/` into direct Addition practice without onboarding.

4. **Operation Preference and Domain Fallback Boundary Contracts (`PracticeConfigurationTests`, `PracticeOperationPreferencePolicy`)**:
   - **Application Preference Default**: Fresh installations and preference resets default strictly to Addition only (`[OperationType.Addition]`). This policy is enforced at the application/preference store boundary via `MauiPreferenceStore` missing-key semantics.
   - **Generic Domain Fallback**: `PracticeOperationPreferencePolicy.NormalizeEnabledOperations(null)` and `NormalizeEnabledOperations(empty)` normalize to `AllOperations` (`[Addition, Subtraction, Multiplication, Division]`). The generic domain fallback represents domain-level safety for unconfigured callers and must not be coupled to application-level fresh-user defaults.
   - **Explicit Subsets**: Explicit non-empty subsets (e.g. `[Addition, Subtraction]`) remain preserved without modification.

### Evidence Layers & Validation History (P2 Task Branch)

#### A. Original P2 Implementation & Review Evidence
- **Slice-Level Evidence**:
  - Slice 1 (Addition-only default): 59 passed, 40 targeted regressions passed
  - Slice 2 (Direct Practice startup & returning gate): 7 passed, 28 lifecycle passed, 85 timer/flow passed
  - Slice 3 (Router gate & reset flow): 38 passed, 28 startup regressions passed, MathFirst.App Windows build (0 warnings / 0 errors)
  - Slice 4 (Asset & localization cleanup): 120 passed, 116 passed, 13 passed, MathFirst.App Windows build (0 warnings / 0 errors)
  - Slice 5 (Preference API removal & absence guards): 1 contract passed, Core test build (0 warnings / 0 errors), 97 preference regressions passed, 54 startup/recovery regressions passed, MathFirst.App Windows build (0 warnings / 0 errors)
- **Original Review Verdict**: `P2_REVIEW_APPROVED` (184 targeted tests passed, 0 failed, 0 skipped; 0 Blocker, 0 Major, 2 non-blocking Minor findings).

#### B. Failed Formal FULL_VALIDATION (Candidate `42d8c0884ad3350cad5774ecd5b0098d13ed3e74`)
- **Target Candidate**: `42d8c0884ad3350cad5774ecd5b0098d13ed3e74` (documentation synchronization checkpoint).
- **Debug Full Core Suite**: 1,975 tests completed before abort; 1,941 passed; 34 failed; 0 skipped; exit code 1. The 5-minute blame-hang inactivity detector aborted the testhost during `DeterministicSelectorTerminalLivenessTests.SelectorTotalityProperty_ValidReachableLearnerStatesAlwaysReturnDeterministicFact` (its test-side scheduling search could not encounter non-Addition operations because the generic domain fallback had been narrowed to Addition-only, preventing loop termination). The 34 failures were distributed across multiple regression families. `LongRunIndependentProgressionTests` contributed five of those failures, including synthetic progression-evidence cases where the broken unparameterized operation schedule produced duplicate practice positions correctly rejected by validation; those LongRun failures were separate from the testhost hang.
- **Release Full Core Suite**: NOT EXECUTED (aborted early due to Debug full suite failure).
- **Windows Release Build**: Succeeded with 0 warnings and 0 errors (`net10.0-windows10.0.19041.0`).
- **Android Release Build**: Succeeded with 0 warnings and 0 errors (`net10.0-android36.0`).
- **NuGet Vulnerability Audit**: Succeeded with 0 vulnerable packages.
- **Focused P2 Release Confirmation**: 76 passed, 0 failed.
- **Overall Formal Verdict**: `FULL_VALIDATION_FAILED`. Partial build and audit successes do not override full test suite validation failure.

#### C. Validation-Fix Targeted Evidence (Candidate `085b929f058eb1ba4477f2bdc1412a09c218d648`)
- **Target Candidate**: `085b929f058eb1ba4477f2bdc1412a09c218d648` (`fix(practice): separate app defaults from domain fallback`).
- **Review Verdict**: `P2_VALIDATION_FIX_REVIEW_APPROVED`.
- **TDD RED Phase**: `PracticeConfigurationTests` reproduced three domain-boundary failures (missing/empty selection normalized to Addition-only instead of `AllOperations`; corrupt all-false recovery produced one operation instead of four; unparameterized scheduling defaulted away from canonical four-operation scheduling).
- **TDD GREEN Phase**:
  - `PracticeConfigurationTests`: 46 passed, 0 failed.
  - Previously failing regression families after correction:
    - `IndependentSelectorTests`: 52 passed, 0 failed
    - `GuidedNumberSpaceSelectionTests`: 10 passed, 0 failed
    - `DenseProgressionTests`: 27 passed, 0 failed
    - `FactEligibilityRegressionTests`: 23 passed, 0 failed
    - `LongRunIndependentProgressionTests`: 7 passed, 0 failed (duplicate-position failures resolved)
    - `DeterministicSelectorTerminalLivenessTests`: 57 passed, 0 failed (no hang)
    - `FinalIntegrationCoverageTests`: 2 passed, 0 failed
    - `BoundedSelectionIntegrationTests` + `SubmissionIntegrityAndPublishBoundaryTests` + `StaleSelectionEvidenceRemediationTests`: 33 passed, 0 failed
  - Focused P2 contract regression set: 77 passed, 0 failed.
- **Evidence Boundary Principles**: Targeted implementation evidence only. Overlapping test runs are not summed into fabricated test totals. This evidence does NOT constitute `FULL_VALIDATION`.
- **Validation & Merge State**: Corrected candidate `985012dfe6d0415bfa8e8c730ffa8f9fb548effd` passed formal full validation (`P2_FULL_VALIDATION_PASSED`) with 2,014 passing Core tests; merged into `main` via PR #63 at merge commit `1b485091755294221b6f242e174d99c168fc8e9d`.

---

## 25. P2b Gameplay and Startup Refinements Contracts & Reviewed Test Evidence

The bounded P2b package implements digit-scaled Cyber Defense critical hit timing based on answer length, aligns radar countdown arc and damage scoring to a single shared authority, and places fresh practice startup behind `InitialReadyGate` orientation without active timing before explicit Start. This behavior is covered by automated contract and regression suites in `MathFirst.Core.Tests` and `MathFirst.App`:

1. **Digit-Scaled Critical Hit Timing Contracts (`CyberDefenseCalibrationGateTests`, `Session`)**:
   - **Product Rule**: $\text{CriticalHitThresholdMs} = \text{CurrentFactEasyThresholdMs} \times \text{DigitCount}(\text{CurrentFact.CorrectResult})$.
   - **Boundary Scaling**: Asserts $1\times$ easy threshold for 1-digit results ($0, 9$), $2\times$ for 2-digit results ($10, 99$), $3\times$ for 3-digit results ($100, 999$), and $4\times$ for 4-digit results ($1000$).
   - **Pace Calibration Readiness Gate**: Asserts Critical Hits are awarded only after pace calibration readiness ($\ge 24$ timing-eligible positioned Correct attempts). Before calibration, all correct answers deal 1 HP normal damage regardless of response speed.
   - **Correct-But-Slow Damage**: Asserts correct answers outside the critical hit window deal standard 1 HP normal damage.

2. **Shared Radar Arc and Scoring Authority (`TrainingSession`, `CyberDefenseBattleScene`)**:
   - **Single Authority**: Asserts both the Cyber Defense radar countdown arc and the combat damage scoring decision consume `Session.CurrentFactCriticalHitThresholdMs`.
   - **Radar Visual Alignment**: Asserts the radar sweep/countdown visually matches the exact mathematical window allowed for a Critical Hit.

3. **Fresh Startup Ready Gate Orientation Contracts (`DirectToPracticeStartupTests`, `Home.razor`)**:
   - **Pre-Attempt Orientation (`InitialReadyGate`)**: Asserts both fresh learners and returning learners mount Practice behind `InitialReadyGate`.
   - **Fresh vs. Returning Presentation**: Asserts fresh learners (without completed practice history) see no progress overview, while returning learners see a concise progress overview of enabled operations.
   - **Active Timing Suppression Before Start**: Asserts active timing does not run before explicit Start (`IsTimingActive == false`, `ActiveElapsed == 0`, `IsInterrupted == false`).
   - **Running Practice Transition**: Asserts pressing explicit "Start" / "Resume" transitions to `PracticeGate.Running` and begins active interaction timing from zero.
   - **No Wizard Restoration**: Asserts zero onboarding wizard components, routes, or questionnaires are reintroduced.

4. **Strict Learning Non-Interference Boundary Contracts (`AdaptiveLearningPolicyFinalRegressionTests`, `TelemetryLearningNonInterferenceTests`)**:
   - Asserts digit-scaled Critical Hit timing is strictly a presentation and gameplay threshold.
   - Asserts zero mutation to underlying `CurrentFactEasyThresholdMs`, `CurrentFactFluencyThresholdMs`, `CurrentFactExpectedPaceMs`, `ResponseLatencyMs`, `AttemptOutcome`, `IsFluent`, `IsInterrupted`, `TimingEvidenceEligible`, `AdaptiveAttemptClassifier`, `FsrsRatingMapper`, FSRS card state, adaptive pace shrinkage, band progression, remediation, `PracticePosition`, telemetry export schema v2, or SQLite persistence.
   - Asserts that a multi-digit answer may exceed the normal learning Easy threshold (rated non-Easy / non-fluent) while earning a Cyber Defense Critical Hit; this separation is intentional and verified.

### Implementation & Review Test Evidence (Candidate `11181fe0d3e4b7c752e15815432f66b6c862a61b`)

- **Candidate Commit**: `11181fe0d3e4b7c752e15815432f66b6c862a61b` (Slice 3 HEAD on `feat/p2b-gameplay-startup-refinements`).
- **Base Commit**: `1b485091755294221b6f242e174d99c168fc8e9d` (`main` after PR #63 merge).
- **Consolidated Review Verdict**: `P2B_REVIEW_APPROVED` (0 Blocker, 0 Major, 0 Minor, 0 Nit, 1 Note regarding test helper naming).
- **Implementation Core Test Evidence**: **2,027 passed**, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Slice-Level Targeted Evidence**:
  - *Slice 1 (`33d3552fa619d24a759022096695ac069faa0260`)*:
    - `CyberDefenseCalibrationGateTests` GREEN: 20 passed, 0 failed, 0 skipped.
    - Targeted Cyber Defense / adaptive regressions: 319 passed, 0 failed, 0 skipped.
  - *Slice 2 (`cb07353507755712223db58539b48276302410e0`)*:
    - `CyberDefenseUiContractTests` + `CyberDefenseCalibrationGateTests`: 58 passed, 0 failed, 0 skipped.
    - CyberDefense filtered group: 79 passed, 0 failed, 0 skipped.
    - Adaptive rating / calibration / telemetry non-interference group: 49 passed, 0 failed, 0 skipped.
    - Full Core at Slice 2: 2,026 passed, 0 failed, 0 skipped.
  - *Slice 3 (`11181fe0d3e4b7c752e15815432f66b6c862a61b`)*:
    - `DirectToPracticeStartupTests`: 8 passed, 0 failed, 0 skipped.
    - Adjacent interruption / onboarding / reset / responsive group: 92 passed, 0 failed, 0 skipped.
    - Full Core: 2,027 passed, 0 failed, 0 skipped.
  - *Evidence Note*: Focused runs overlap across target filter boundaries and are reported independently without summing.

### Evidence Boundary Principles & Validation State

- **Implementation Evidence Boundary**: The 2,027 passing Core tests represent implementation and review evidence. They do **NOT** constitute formal exact-candidate `FULL_VALIDATION` (which requires complete dual Debug/Release execution, clean builds, NuGet security audit, and full repository hygiene checks).
- **Physical Device Boundary**: Pre-P2b observations on Samsung SM-S948B (Galaxy S26 Ultra, Android 16) motivated the P2b refinements; candidate `11181fe0d3e4b7c752e15815432f66b6c862a61b` has **NOT** been tested on physical hardware.
- **Delivery State**: P2b achieved exact-candidate `FULL_VALIDATION_PASS` and was merged into `main` via PR #64 at merge commit `f580a7154a4043a5097ffd852b5cf454be2cc397`.

---

## 26. P3 Cumulative Operation Unlock Progression Contracts & Reviewed Test Evidence

> **Superseded unlock predicate**: Issue #114 / [ADR-0013](decisions/ADR-0013-d10-proficiency-gated-operation-unlock.md) replaced the tolerant D01 readiness below with D10 prerequisite mastery for live advancement. The affected P3 suites were adapted (see §38). This section remains the historical P3 record.

The P3 implementation establishes a cumulative arithmetic progression across four discrete stages in `PracticeMode.CurriculumManaged`, governed by monotonic persisted learner state, tolerant prerequisite D01 frontier readiness, and aggregate broad weakness gating. This behavior is covered by automated contract, regression, and simulation suites in `MathFirst.Core.Tests`:

1. **Cumulative Operation Unlock Progression Contracts (`CurriculumUnlockPolicyTests`, `CurriculumStage`)**:
   - **Four Cumulative Stages**:
     - Stage 1: Addition ($+$)
     - Stage 2: Addition & Subtraction ($+$, $-$)
     - Stage 3: Addition, Subtraction, & Multiplication ($+$, $-$, $\times$)
     - Stage 4: Addition, Subtraction, Multiplication, & Division ($+$, $-$, $\times$, $\div$)
   - **Tolerant Prerequisite D01 Readiness**: Stage transitions require full D01 frontier introduction (`IntroducedFactIds.ContainsAll(prerequisiteFrontier)`) and $\le 1$ prerequisite `NeedsRemediation` fact (or `BandIndex >= 1`).
   - **Aggregate Broad Weakness Gating**: Stage advancement is blocked if aggregate broad weakness is detected ($\ge 2$ eligible `NeedsRemediation` facts across all active operations). Broad weakness respects acquisition ownership, active progression, and effective Guided number space gates.
   - **Decoupled Non-Factors**: Operation unlock does not depend on chronological age, school grade, onboarding answers, arbitrary attempt counts, response latency, pace calibration readiness, Cyber Defense Critical Hit scoring, or fluency alone.

2. **Persistence Schema V9 & Conservative Migration Contracts (`SchemaV9MigrationTests`, `LearnerStore`)**:
   - **Schema V9 Invariants**: Persists `curriculum_stage` INTEGER NOT NULL DEFAULT 1 (`CHECK (curriculum_stage BETWEEN 1 AND 4)`) in table `learner_progression`.
   - **Atomic State Commit**: `CurriculumStage` is committed atomically alongside attempts, item learning states, operation progression, FSRS states, and `PracticePosition`. Persistence failures roll back completely without publishing an unlock.
   - **Conservative Migration**: V8 $\to$ V9 migration computes stage from cumulative historical evidence (BandIndex $\ge 1$ or full D01 introduction with $\le 1$ weak fact). UI preference booleans, historical Custom-mode access, and unearned Division attempts have zero stage migration authority.
   - **Dormant History Preservation**: Historical progression, FSRS states, and attempt records for locked operations remain preserved and resume seamlessly when the operation is unlocked.

3. **Monotonicity & Reset Lifecycle Contracts (`P3MonotonicityRegressionTests`, `ResetWorkflowTests`)**:
   - **Monotonic Progression (M1–M7 Properties)**: An earned `CurriculumStage` never regresses during normal learning. Emergent broad weakness blocks only advancement to the *next* stage and cannot relock the current stage.
   - **Reset Invariants**: Explicit learning-destructive resets (`Reset Learning Progress`, `Full Local Reset`) restore stage to Stage 1. UI preference resets (`Reset UI Preferences`) restore settings defaults without altering `CurriculumStage`.

4. **Practice Mode Separation & Settings Contracts (`SettingsUnlockContractTests`, `PracticeSession`)**:
   - **CurriculumManaged Mode**: Standard practice mode where active operations derive strictly from `CurriculumStage`. Operation controls in Settings render as read-only unlock indicators. Guided Number-Space Gate operates with Addition Ceiling coupling until G3 decoupling at `BandIndex >= 3`.
   - **Custom Mode**: Explicit diagnostic/testing/legacy mode where active operations derive from stored or programmatic operation preferences. Normal application Settings remains read-only for curriculum operation status; P3 does not expose interactive Custom-mode operation controls.
   - **Benchmark Isolation**: The 482 multi-operation benchmark suite executes under `PracticeMode.Custom` with all four operations enabled from start to isolate MF-LEARN-006 remediation authority from curriculum unlock gates.

5. **Learner Persona Simulations & Regression Coverage (`P3PersonaSimulationRegressionTests`, `P3SchedulerTransitionRegressionTests`, `P3LegacyDormantEvidenceRegressionTests`)**:
   - **Persona A (Struggling Beginner)**: Retained safely in Stage 1 Addition; broad weakness prevents premature Subtraction unlock until foundational mastery is achieved.
   - **Persona B (Mixed Learner with Single Weak Fact)**: Advances through Stage 2 and Stage 3 despite a single isolated difficult fact; broad weakness triggers only upon accumulating $\ge 2$ concurrent weak facts.
   - **Persona C (Fluent / Accelerated Learner)**: Rapidly unlocks Stage 2, Stage 3, and Stage 4 upon completing foundational D01 frontiers with high accuracy.
   - **Scheduler Transitions**: Verifies smooth 10-slot role distribution expansion across 1 $\to$ 2 $\to$ 3 $\to$ 4 active operations without starvation, role inversion, or duplicate positions.

### Implementation & Review Test Evidence (Candidate `d1e794cf529598e1d57ae39dbe790bc51ede81d5`)

- **Candidate Commit**: `d1e794cf529598e1d57ae39dbe790bc51ede81d5` (Slice 4 HEAD on `feat/p3-cumulative-operation-unlock-progression`).
- **Base Commit**: `f580a7154a4043a5097ffd852b5cf454be2cc397` (`main` after PR #64 merge).
- **Consolidated Review Verdict**: `P3_REVIEW_APPROVED` (0 Blocker, 0 Major, 0 Minor, 0 Nit, 3 informational Notes).
- **Implementation Core Test Evidence**: **2,196 passed**, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Focused P3 Test Evidence (169 passed, 0 failed, 0 skipped)**:
  - `CurriculumUnlockPolicyTests`: 42 passed
  - `SchemaV9MigrationTests`: 23 passed
  - `TrainingSessionUnlockIntegrationTests`: 21 passed
  - `SettingsUnlockContractTests`: 15 passed
  - `P3PersonaSimulationRegressionTests`: 18 passed
  - `P3MonotonicityRegressionTests`: 20 passed
  - `P3SchedulerTransitionRegressionTests`: 16 passed
  - `P3LegacyDormantEvidenceRegressionTests`: 14 passed
- **High-Risk Adjacent Suites**: 190 passed, 0 failed, 0 skipped (across `PracticeBalanceIntegrationTests`, `GuidedNumberSpaceSelectionTests`, `PracticeSessionIntegrationTests`, `StaleSelectionEvidenceRemediationTests`, `BoundedSelectionIntegrationTests`, and `ResetWorkflowTests`).

### Evidence Boundary Principles & Validation State

- **Implementation Evidence Boundary**: The 2,196 passing Core tests represent REVIEW_ONLY implementation and review evidence. They do **NOT** constitute formal exact-candidate `FULL_VALIDATION` (which requires dual Debug/Release execution, clean builds, NuGet security audit, and full repository hygiene checks).
- **Delivery State**: P3 achieved exact-candidate `FULL_VALIDATION_PASS` and was merged into `main` via PR #65 at merge commit `759389650778f5d7b6a334b15556c5f31f6de5d0` (post-merge tests: 2,196 passed, 0 failed, 0 skipped; Schema V9 live; ADR-0012 authoritative).

---

## 27. P4 Settings Simplification Contracts & Reviewed Test Evidence

The P4 implementation simplifies the normal Settings page by removing user-facing Practice Time selection (Standard, No Time Pressure, 30s, 45s, 60s), eliminating obsolete transitional UI while preserving all required Settings surfaces, read-only curriculum operation status, and lower-level Practice Time compatibility plumbing. This behavior is covered by the permanent P4 contract suite in `MathFirst.Core.Tests`:

1. **Absence of Practice Time UI & Bindings (`SettingsSimplificationContractTests`)**:
   - Asserts complete removal of the Practice Time card, mode choices (Standard, No Time Pressure, 30s, 45s, 60s), radio buttons, and UI bindings from `Settings.razor`.
   - Asserts removal of unused practice-time UI CSS classes from `app.css`.
   - Asserts that normal practice operates deadline-free (`HasEnforcedDeadline = false`) without presenting deadline options.

2. **Retention of Lower-Level Practice Time Plumbing (`SettingsSimplificationContractTests`)**:
   - Asserts full retention of `PracticeTimeSetting`, `PracticeTimePreferencePolicy`, `IPreferenceStore` practice-time methods (`GetPracticeTime`, `SetPracticeTime`), `MauiPreferenceStore` persistence, and `TrainingSession` timing plumbing.
   - Asserts retention of `AttemptOutcome.Timeout` semantics and explicit/legacy timeout grading paths for backward compatibility, custom testing, and domain plumbing.
   - Asserts that existing persisted Practice Time preference values remain completely harmless with zero database or preference migration required.

3. **Retention of Required Settings Surfaces (`SettingsSimplificationContractTests`)**:
   - Asserts retention of Language selection (English, German, Russian).
   - Asserts retention of Theme / Appearance selection (System, Light, Dark).
   - Asserts retention of read-only arithmetic operation status display.
   - Asserts retention of Keypad layout selection (Numpad, Phone).
   - Asserts retention of Haptic feedback toggle.
   - Asserts retention of in-app Privacy Policy entry card and navigation.
   - Asserts retention of three distinct two-step reset actions (*Reset Learning Progress*, *Restore Default Settings*, *Full Local Reset*).
   - Asserts retention of Version / Build identity information.
   - Asserts retention of Tester diagnostics and telemetry export/share controls.

4. **Read-Only Curriculum Operation Presentation & Authority (`SettingsSimplificationContractTests`)**:
   - Asserts operation controls render strictly as read-only "Locked" / "Unlocked" status indicators derived from `CurriculumUnlockPolicy` and `CurriculumStage`.
   - Asserts Settings contains no interactive operation toggles, cannot unlock locked operations, and cannot disable unlocked `CurriculumManaged` operations.
   - Asserts `CurriculumStage` remains the sole operation-unlock authority under `PracticeMode.CurriculumManaged`.
   - Asserts `PracticeMode.Custom` remains explicit preference-driven behavior without interference from normal Settings simplifications.

5. **Reset Semantics & Settings Lifecycle (`SettingsSimplificationContractTests`)**:
   - Asserts *Restore Default Settings* resets preferences (including restoring default plumbing values) and preserves learning progress and `CurriculumStage`.
   - Asserts *Reset Learning Progress* resets learning data and resets `CurriculumStage` to Stage 1 while preserving UI preferences.
   - Asserts *Full Local Reset* resets learning data, resets `CurriculumStage` to Stage 1, restores default preferences, and purges telemetry cache.
   - Asserts navigating to Settings cleanly pauses active interaction timing, and returning to practice preserves or cleanly reconciles prospective question state.

### Implementation & Review Test Evidence (Candidate on `feat/p4-settings-simplification`)

- **Permanent Contract Suite**: `tests/MathFirst.Core.Tests/SettingsSimplificationContractTests.cs` (8 tests).
- **Consolidated Review Verdict**: `P4_COMPLETE_REVIEW_APPROVED` (0 Blocker, 0 Major, 0 Minor, 0 Nit, 0 Note; test classification: 2 UNIQUE P4 CONTRACT, 6 VALUABLE CONSOLIDATION).
- **Test Evidence Reported & Confirmed**:
  - *Dedicated P4 Contract Suite*: **8 passed**, 0 failed, 0 skipped.
  - *Focused Settings / Reset / Config set*: **220 passed**, 0 failed, 0 skipped.
  - *P3 High-Risk Regression set*: **169 passed**, 0 failed, 0 skipped.
  - *P1/P1b Adjacent Regression set*: **107 passed**, 0 failed, 0 skipped.
  - *Full Core Test Suite*: **2,204 passed**, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
  - *`git diff --check`*: PASS.

### Evidence Boundary Principles & Validation State

- **Implementation Evidence Boundary**: The 2,204 passing Core tests represent implementation and review evidence.
- **Exact-Candidate FULL_VALIDATION Evidence**: Candidate `edcc150039f369b8f809982499a5e1b2714e064c` achieved `FULL_VALIDATION_PASS` across Core Debug (2,204 passed), Core Release (2,204 passed), Windows Release build (0 warnings / 0 errors), Android Release build (0 warnings / 0 errors), NuGet vulnerability audit (0 vulnerable packages), and markdown link audit (36 documents / 297 relative links / 0 broken).
- **Delivery State**: P4 was merged into `main` via PR #66 at merge commit `8400151ff080caecf024a418a9b6b8ada4873c2d` on 2026-10-07.

---

## 28. P5 Cyber Defense Visual Consistency Contracts & Review Test Evidence

The P5 implementation aligns secondary application surfaces (Settings, Privacy, secondary dialogs, overlays, and Not Found) with the established Cyber Defense visual identity following Option A (Scoped Cyber Defense Pattern Reuse), without introducing a new design system or parallel token subsystem. This behavior is covered by three permanent contract suites in `MathFirst.Core.Tests`:

1. **Secondary Surface Visual Contracts (`SecondarySurfaceVisualContractTests`) (6 tests)**:
   - Asserts Settings cards, read-only operation status, and Unlocked/Locked status badges use technical surface framing and emerald cyber accents.
   - Asserts Keypad selection cards and previews reuse Cyber Defense keypad styling.
   - Asserts Reset confirmation panels and Version/Build metadata share secondary styling.
   - Asserts Tester diagnostics and telemetry export actions integrate with secondary card styling.
   - Asserts Privacy Policy surface shares unified secondary card styling.
   - Asserts read-only operation cascade specificity prevents inadvertent toggle behavior.

2. **Secondary Dialog Visual Contracts (`SecondaryDialogVisualContractTests`) (6 tests)**:
   - Asserts `InitialReadyGate` progress overview uses technical surface framing and high-contrast typography.
   - Asserts `ManualPauseGate` session summary retains danger-accented pause treatment while adopting cyber framing.
   - Asserts `TeachingIntervention` dialog adopts technical card framing with zero learning mutation.
   - Asserts `SessionCheckIn` dialog retains Keep Going / Take a Break actions with dark cyber framing.
   - Asserts `IncorrectFeedback` card uses semantic danger accents with cyber framing.
   - Asserts `NotFound.razor` reuses secondary card styling while strictly preserving `@page "/not-found"`, `MainLayout`, localized title/description, `IAppBackNavigationCoordinator`, and navigation to `"/"`.

3. **Secondary Visual & Accessibility Contracts (`SecondaryVisualAccessibilityContractTests`) (6 tests)**:
   - Asserts centralized keyboard focus ring contract covers `.keypad-choice-card:focus-visible`.
   - Asserts transitions and hover transforms are suppressed under `@media (prefers-reduced-motion: reduce)`.
   - Asserts static theme token contrast contracts for Light, Dark, and System appearance modes.
   - Asserts responsive and overflow safeguards for secondary surfaces.
   - Asserts read-only operation status cascade specificity.
   - Asserts strict isolation and zero impact on active gameplay coordinates (`MF-UX-008`).

### Implementation & Review Test Evidence (Candidate on `feat/p5-cyber-defense-visual-consistency`)

- **Permanent Contract Suites**:
  - `tests/MathFirst.Core.Tests/SecondarySurfaceVisualContractTests.cs`: 6 tests
  - `tests/MathFirst.Core.Tests/SecondaryDialogVisualContractTests.cs`: 6 tests
  - `tests/MathFirst.Core.Tests/SecondaryVisualAccessibilityContractTests.cs`: 6 tests
  - Total permanent P5 contract tests: **18 tests**
- **Consolidated Review Verdict**: `P5_COMPLETE_REVIEW_APPROVED` (Slice 1 `P5_SLICE_1_REVIEW_APPROVED`, Slice 2 `P5_SLICE_2_REVIEW_APPROVED`, Slice 3 `P5_SLICE_3_REVIEW_APPROVED`).
- **Test Evidence Reported & Confirmed**:
  - *Dedicated P5 Contract Suites*: **18 passed**, 0 failed, 0 skipped.
  - *Full Core Test Suite (Debug)*: **2,222 passed**, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
  - *`git diff --check`*: PASS.

### Evidence Boundary Principles & Validation State

- **Implementation Evidence Boundary**: The 2,222 passing Core tests represent implementation and review evidence.
- **Exact-Candidate FULL_VALIDATION Evidence**: Candidate `80f08e4ad2eb33c5e884e869766bb765bbf1277a` achieved `FULL_VALIDATION_PASS` across Core Debug (2,222 passed), Core Release (2,222 passed), Windows Release build (0 warnings / 0 errors), Android Release build (0 warnings / 0 errors), NuGet vulnerability audit (0 vulnerable packages), and markdown link audit.
- **Delivery State**: P5 was merged into `main` via PR #67 at merge commit `aeb7bc46e8b425d9da95493a367f99f7ed330871` on 2026-10-07.

---

## 29. P6 Tester Diagnostics / Telemetry Release Boundary Contracts & Review Test Evidence

The P6 implementation establishes strict compile/profile boundaries isolating Tester diagnostic and telemetry export controls from non-Tester/production builds while preserving existing telemetry, persistence, and reset contracts. This behavior is covered by permanent contract and regression suites across 11 test suites in `MathFirst.Core.Tests`:

1. **Build Property and Compile Symbol Isolation (`ReleaseProfileContractTests`, `MathFirst.App.csproj`)**:
   - Asserts MSBuild property `MathFirstEnableTesterDiagnostics` defaults to `true` under `Configuration == 'Debug'` and `false` under non-Debug/Release configurations.
   - Asserts explicit caller-provided values (`-p:MathFirstEnableTesterDiagnostics=true` or `false`) override configuration defaults deterministically.
   - Asserts compile symbol `MATHFIRST_TESTER_DIAGNOSTICS` is defined if and only if `MathFirstEnableTesterDiagnostics == true`.

2. **Component Isolation & Dedicated Presentation (`TesterDiagnosticsContractTests`, `SettingsTelemetryUiContractTests`)**:
   - Asserts `Settings.razor` delegates tester diagnostics presentation to the isolated `TesterDiagnosticsSection` component.
   - Asserts `Settings.razor` no longer directly injects or depends on `IAppPlatformInfo`, `IClipboardService`, `TelemetryExportCoordinator`, `ITelemetryJsonSerializer`, or `ITelemetryShareService`.
   - Asserts that when `MATHFIRST_TESTER_DIAGNOSTICS` is defined, `TesterDiagnosticsSection` renders Copy Diagnostic Info and Export Telemetry actions with busy-state indicators and localized feedback.
   - Asserts that when `MATHFIRST_TESTER_DIAGNOSTICS` is absent, `TesterDiagnosticsSection` compiles to an empty dependency-free component rendering zero diagnostic DOM markup or actions.

3. **Conditional vs. Shared DI Composition (`TesterDiagnosticsContractTests`, `MauiProgram.cs`)**:
   - Asserts Tester-only services (`IAppPlatformInfo`, `IClipboardService`, `ITelemetryJsonSerializer`, `ITelemetryShareService`, `TelemetryExportCoordinator`) are registered conditionally if and only if `MATHFIRST_TESTER_DIAGNOSTICS` is enabled.
   - Asserts shared application services (`AppBuildInfo`, `IInstallationIdStore`, `IInstallationIdProvider`, `ITelemetryShareCacheCleaner`, `IAppResetCoordinator`) remain registered across all profiles.

4. **Shared Full Local Reset Cache Cleanup (`AppResetCoordinatorTests`, `ResetWorkflowTests`)**:
   - Asserts `ITelemetryShareCacheCleaner` and `MauiTelemetryShareCacheCleaner` purge the `telemetry-share` cache directory on Full Local Reset across all build profiles (Tester, Local Release, Production).
   - Asserts Full Local Reset clears the persistent installation ID, resets learner database, restores UI and operation preferences, and navigates to `/` across all profiles.

5. **ReleaseTool Metadata Propagation (`ReleaseProfileContractTests`, `TesterApkPackagingContractTests`, `AndroidPackageCommand.cs`)**:
   - Asserts `tools/MathFirst.ReleaseTool` explicitly propagates `MathFirstBuildClassification` (`Tester`, `SourceCandidate`, `Production`) and `MathFirstSourceCommit` (authoritative repository HEAD SHA) to MSBuild invocations.
   - Asserts Tester profile sets `MathFirstEnableTesterDiagnostics = true` and `ApplicationId = com.tachiguro.mathfirst.tester`.
   - Asserts SourceCandidate and Production profiles set `MathFirstEnableTesterDiagnostics = false` and `ApplicationId = com.tachiguro.mathfirst`.

6. **Telemetry, Persistence, and Learning Non-Interference (`TelemetryExportCoordinatorTests`, `NativeIdentityContractTests`, `AndroidFileProviderContractTests`)**:
   - Asserts learner persistence Schema V9, `attempt_history` schema, FSRS telemetry, and `telemetry_export_schema_v2` (16 properties) remain untouched without data loss or schema migrations.
   - Asserts Android `FileProvider` configuration strictly limits access to the `telemetry-share` cache subpath.

### Implementation & Review Test Evidence (Candidate on `feat/p6-tester-diagnostics-release-boundary`)

- **Permanent Contract & Regression Suites (117 focused P6 tests)**:
  - `ReleaseProfileContractTests`: 5 passed
  - `TesterApkPackagingContractTests`: 23 passed
  - `TesterDiagnosticsContractTests`: 9 passed
  - `SettingsTelemetryUiContractTests`: 10 passed
  - `SettingsUnlockContractTests`: 12 passed
  - `SettingsSimplificationContractTests`: 8 passed
  - `NativeIdentityContractTests`: 6 passed
  - `AndroidFileProviderContractTests`: 16 passed
  - `AppResetCoordinatorTests`: 7 passed
  - `ResetWorkflowTests`: 8 passed
  - `TelemetryExportCoordinatorTests`: 13 passed
- **Adjacent P5 Visual Regression**: 18 passed (`SecondarySurfaceVisualContractTests`, `SecondaryDialogVisualContractTests`, `SecondaryVisualAccessibilityContractTests`).
- **Full Core Test Suite (Debug)**: **2,228 passed**, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Windows Compile Matrix Verification**:
  - `Configuration=Debug`: 0 warnings, 0 errors
  - `Configuration=Release`: 0 warnings, 0 errors
  - `Configuration=Release -p:MathFirstEnableTesterDiagnostics=true`: 0 warnings, 0 errors
- **Android Target `Compile` Verification**:
  - Tester-like (`Configuration=Release -p:MathFirstEnableTesterDiagnostics=true -p:MathFirstBuildClassification=Tester -p:ApplicationId=com.tachiguro.mathfirst.tester`): 0 warnings, 0 errors
  - SourceCandidate-like (`Configuration=Release -p:MathFirstEnableTesterDiagnostics=false -p:MathFirstBuildClassification=SourceCandidate -p:ApplicationId=com.tachiguro.mathfirst`): 0 warnings, 0 errors
  - Production-like (`Configuration=Release -p:MathFirstEnableTesterDiagnostics=false -p:MathFirstBuildClassification=Production -p:ApplicationId=com.tachiguro.mathfirst`): 0 warnings, 0 errors
- **Consolidated Review Verdict**: `P6_COMPLETE_REVIEW_APPROVED` (Slice 1 `P6_SLICE_1_REVIEW_APPROVED`, Slice 2 `P6_SLICE_2_REVIEW_APPROVED`, Slice 3 `P6_SLICE_3_REVIEW_APPROVED`).

### Evidence Boundary Principles & Formal Validation State

- **Implementation Evidence Boundary**: The 2,228 passing Core tests and compile matrix results represent implementation and review evidence.
- **Tooling & Device Boundary**: Android compile verification used `-t:Compile` to verify compilation across profiles without executing packaging, signing, emulator, simulator, physical device, or ADB operations.

#### Historical First Formal FULL_VALIDATION Attempt (Candidate `a711c07d80ab2cc3873cbb5a0de96803fabe116b`)
- **Candidate**: `a711c07d80ab2cc3873cbb5a0de96803fabe116b`
- **Result**: `P6_FULL_VALIDATION_FAILED` (Historical)
- **Failure Phase**: Documentation current-state consistency gate (`FINDING-P6-DOC-STALE-STATE`)
- **Failure Cause**: Committed candidate documentation still described pre-commit lifecycle state (asserting P6 was uncommitted, 0 commits ahead of main, in DOCUMENT_ONLY, awaiting initial documentation review and commit).
- **Execution & Skipped Gate Evidence Boundary**:
  - Exact candidate identity, path existence, and whitespace diff checks passed (`git diff --check`).
  - P6 static contract presence was confirmed.
  - MSBuild property matrix was skipped fail-closed.
  - Core Debug test suite execution was skipped.
  - Core Release test suite execution was skipped.
  - Windows builds were skipped.
  - Android builds were skipped.
  - NuGet vulnerability security audit was skipped.
  - Markdown repository link and anchor audit was skipped.
  - No implementation, compilation, or test regression was established.
  - Downstream gates were skipped fail-closed. Documentation was subsequently remediated in commit `bceede18dd5bc2007f4bdc211f721979a50f2c35`.

#### Final Formal P6 FULL_VALIDATION (Candidate `bceede18dd5bc2007f4bdc211f721979a50f2c35`)
- **Candidate**: `bceede18dd5bc2007f4bdc211f721979a50f2c35`
- **Result**: `P6_FULL_VALIDATION_PASSED`
- **Formal Verification Evidence**:
  - **Core Debug Test Suite**: 2,228 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
  - **Core Release Test Suite**: 2,228 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
  - **Dedicated Permanent P6 Contracts**: 117 passed across 11 suites.
  - **P5 UI Regressions**: 18 passed across 3 suites.
  - **Windows Build Matrix**:
    - `Release` (non-Tester default): 0 warnings, 0 errors
    - `Release -p:MathFirstEnableTesterDiagnostics=true`: 0 warnings, 0 errors
    - `Debug`: 0 warnings, 0 errors
  - **Android Profile Compile Matrix**:
    - Tester-like (`Release -p:MathFirstEnableTesterDiagnostics=true -p:MathFirstBuildClassification=Tester -p:ApplicationId=com.tachiguro.mathfirst.tester`): 0 warnings, 0 errors
    - SourceCandidate-like (`Release -p:MathFirstEnableTesterDiagnostics=false -p:MathFirstBuildClassification=SourceCandidate -p:ApplicationId=com.tachiguro.mathfirst`): 0 warnings, 0 errors
    - Production-like (`Release -p:MathFirstEnableTesterDiagnostics=false -p:MathFirstBuildClassification=Production -p:ApplicationId=com.tachiguro.mathfirst`): 0 warnings, 0 errors
  - **NuGet Vulnerability Security Audit**: 0 known vulnerable packages.
  - **Markdown Repository Link & Anchor Audit**: 36 documents, 299 relative file links, 1 relative fragment link, 0 broken file links, 0 broken fragments.
  - **Candidate Diff Check**: `git diff --check` PASS.
  - **Final Repository Immutability**: PASS.
- **Integration & Delivery Evidence**:
  - Pushed to `origin/feat/p6-tester-diagnostics-release-boundary`.
  - Pull Request #68 merged to `main` at merge commit `049ec1d5d3859a139f8d5493d6dae7607d321b02`.
  - Merged tree `817ee7b250c5bed555f4c4bce8852dce5d8dbf68` is identical to validated candidate tree `817ee7b250c5bed555f4c4bce8852dce5d8dbf68`.
  - `POST_MERGE_SYNC_ONLY` completed with clean working tree, clean index, and zero content drift.
  - Step 55 remains unauthorized; Build 4 does not exist.

---

## 30. MF-AUDIT-002 / P8 Test-Coverage Audit & Targeted Hardening Contracts & Reviewed Test Evidence

The bounded P8 package executes a factual test-coverage baseline audit across the four production assemblies and hardens critical domain, persistence, and release policy invariants across three reviewed implementation slices plus one review-approved validation test-infrastructure remediation. This hardening is covered by permanent unit, property, and contract suites in `MathFirst.Core.Tests`:

1. **Critical Domain Invariants Hardening (Slice 1, Commit `76e718006c2adc5953995d99bbfc1451dc8e63c1`)**:
   - **Broad Weakness Policy Contracts (`BroadWeaknessPolicyTests.cs`)**: Verifies multi-operation and single-operation broad weakness detection rules ($\ge 2$ active weak facts across active curriculum/operation space), context filtering, and suppression of opportunistic `New` fact acquisition during struggle.
   - **Curriculum Invariant Properties (`CurriculumInvariantPropertyTests.cs`)**: Property-based and deterministic verification of curriculum band structures, monotonically ordered fact indices, exact fact ID formation, digit novelty thresholds, and non-empty band definitions across Addition, Subtraction, Multiplication, and Division.
   - **Unlock Policy Boundary Regressions (`CurriculumUnlockPolicyTests.cs`)**: Verifies prerequisite D01 frontier readiness, single-error tolerance, monotonic stage properties, and aggregate weakness gating across Stage 1 $\to$ 2 $\to$ 3 $\to$ 4 transitions.
   - **Deterministic Scheduler Bounds (`DeterministicOperationSchedulerTests.cs`)**: Verifies permutation bag turn allocations, bounded operation frequency, deterministic bag resets, and zero-RNG state neutrality.

2. **Persistence Recovery & Long-Run Invariants Hardening (Slice 2, Commit `56880b3ff3da2c6e06840226ac236dafedba34bd`)**:
   - **SQLite Persistence Conformance (`SqlitePersistenceConformanceTests.cs`)**: Verifies Schema V9 persistence contracts, transaction atomicity, dirty/duplicate submission rejection, practice position monotonicity, revision conflict detection, and idempotent commit replay.
   - **Persistence Recovery & Lifecycle (`PersistenceRecoveryAndLifecycleTests.cs`)**: Verifies post-write evidence preparation recovery, separation of durable database commit from transient session presentation, and non-destructive retry mechanics without duplicate attempt records or store revisions.
   - **Long-Run Independent Progression (`LongRunIndependentProgressionTests.cs`)**: Verifies multi-operation progression stability across extended simulated learning sessions, dual-window structured band advancement, and restart equivalence without session state drift.

3. **Release Tooling & Security Boundaries Hardening (Slice 3, Commit `3558f8cee7b3aad031459990276ff99d73312379`)**:
   - **Release CLI Fail-Closed Contracts (`ReleaseCliFailClosedContractTests.cs`)**: Verifies `MathFirst.ReleaseTool` command-line argument validation, rejection of invalid combinations, fail-closed handling of malformed input files, and clean error reporting without stack trace leaks.
   - **Packaging Input & Signature Verification**: Verifies release keystore input validation, certificate fingerprint validation, and profile boundary assertions across Tester, SourceCandidate, and Production profiles.
   - **Reset Telemetry Share Cache Purge**: Verifies profile-wide `ITelemetryShareCacheCleaner` execution on Full Local Reset across all build profiles.

4. **Audited No-New-Test Decisions (`NO_NEW_TEST_REQUIRED`)**:
   - Formally audited candidate areas and confirmed existing coverage is already sufficient:
     - *Archive Validation*: Existing `AndroidAabValidationTests` and `AndroidApkValidationTests` thoroughly cover archive extraction, bundle structure, and DEX inspection.
     - *Build Profile Boundaries*: Existing `ReleaseProfileContractTests` thoroughly cover compile symbols and MSBuild property defaults.
     - *Reset Exceptions*: Existing `AppResetCoordinatorTests` and `ResetWorkflowTests` thoroughly cover reset failures and rollback handling.
     - *Telemetry / Privacy Boundaries*: Existing `AndroidPackagingContractTests` and `TelemetryLearningNonInterferenceTests` enforce zero network permissions and privacy sanitization.
     - *Guided Gate G3 Decoupling*: Existing `GuidedNumberSpaceSelectionTests` thoroughly cover independent multiplication/division ceiling decoupling at BandIndex $\ge 3$.
     - *Acquisition Ownership Resolver*: Existing `AcquisitionOwnershipResolverTests` thoroughly cover fact-to-band ownership across all operations.

5. **Validation Test-Infrastructure Stabilization & Serialization Architecture**:
   - **Historical Failure**: The first formal exact-candidate FULL_VALIDATION attempt on candidate `0e76bf907653cd1d3256854a53e0c77684787ad4` failed at the Full Core Release gate (2,298 passed / 1 failed; `MathFirst.Core.Tests.TesterApkPackagingContractTests.FailClosed_CliValidate_RejectsTesterProfile` failed with `System.ObjectDisposedException: Cannot write to a closed TextWriter` while `ReleaseCli.RunAsync` wrote through a process-global `Console.Error` stream; historical verdict `MF_AUDIT_002_FULL_VALIDATION_FAILED`).
   - **Failure Classification & Root Cause**: Classified as a TEST-INFRASTRUCTURE CONCURRENCY / ISOLATION DEFECT. ReleaseCli test classes redirected process-global `Console.Error` and `Console.Out` to local `StringWriter` instances. Default xUnit class/collection parallelism allowed another ReleaseCli test to write while a redirected writer had been disposed/restored. Zero production `ReleaseTool` defect established, zero product behavior defect established, 0 production code changes required.
   - **Remediation Architecture**: Introduced the dedicated non-parallel xUnit test collection definition:
     ```csharp
     [CollectionDefinition("ReleaseCli process console", DisableParallelization = true)]
     public sealed class ReleaseCliProcessConsoleCollectionDefinition;
     ```
     and applied `[Collection("ReleaseCli process console")]` across all four participating test suites:
     - `tests/MathFirst.Core.Tests/ReleaseCliFailClosedContractTests.cs`
     - `tests/MathFirst.Core.Tests/TesterApkPackagingContractTests.cs`
     - `tests/MathFirst.Core.Tests/AabPackagingScriptValidationTests.cs`
     - `tests/MathFirst.Core.Tests/TesterApkWorkflowIntegrationTests.cs`
   - **Parallelism Scope**: Serializes only test suites intercepting process-global console streams; assembly-wide parallelism remains active for all other tests.
   - **Non-Blocking Review NIT**: `AabPackagingScriptValidationTests.cs` contains an explicit `using Xunit;` redundant with global using directives; classified as harmless non-blocking NIT.
   - **Remediation Stability Evidence**:
     - Focused four-class Release filter (156 tests): 5 consecutive runs, all 156 passed (0 failed, 0 skipped).
     - Full Core Release: 3 consecutive runs, all 2,299 passed (0 failed, 0 skipped).
     - Full Core Debug: 2,299 passed, 0 failed, 0 skipped.
   - **Remediation Review Verdict**: `MF_AUDIT_002_VALIDATION_REMEDIATION_REVIEW_APPROVED` (0 Blocker, 0 Major, 0 Minor, 1 NIT; confirmed 156 focused Release tests passed, 2,299 Core Release tests passed).

### Corrected Normalized Cobertura Coverage Evidence (Release Configuration)

Coverage measurement methodology uses `coverlet.collector 6.0.4` under `Release` configuration across all four production assemblies with identical test project and parser denominators.

> [!IMPORTANT]
> **Historical Coverage Delta Correction**:
> The earlier PLAN_ONLY percentage delta (+2.73 pp line / +2.64 pp branch; 19,678/21,576 lines, 5,816/7,290 branches) resulted from mixing an earlier multi-run sequence-point framework with the normalized Cobertura parser and is **superseded**. The authoritative apples-to-apples baseline and post-P8 measurements are given below.

| Assembly | Metric | Base (Pre-P8) | Head (Post-P8) | Delta | Delta (pp) |
|---|---|---|---|---|---|
| **MathFirst.Application** | Lines | 4,080 / 4,326 (94.31%) | 4,087 / 4,326 (94.48%) | +7 | +0.16 pp |
| | Branches | 1,289 / 1,537 (83.86%) | 1,296 / 1,537 (84.32%) | +7 | +0.46 pp |
| **MathFirst.Domain** | Lines | 777 / 872 (89.11%) | 811 / 872 (93.00%) | +34 | +3.90 pp |
| | Branches | 385 / 460 (83.70%) | 413 / 460 (89.78%) | +28 | +6.09 pp |
| **MathFirst.Infrastructure.Sqlite** | Lines | 1,695 / 1,781 (95.17%) | 1,701 / 1,781 (95.51%) | +6 | +0.34 pp |
| | Branches | 429 / 540 (79.44%) | 435 / 540 (80.56%) | +6 | +1.11 pp |
| **MathFirst.ReleaseTool** | Lines | 1,710 / 1,889 (90.52%) | 1,731 / 1,889 (91.64%) | +21 | +1.11 pp |
| | Branches | 815 / 1,082 (75.32%) | 839 / 1,082 (77.54%) | +24 | +2.22 pp |
| **TOTAL** | **Lines** | **8,262 / 8,868 (93.17%)** | **8,330 / 8,868 (93.93%)** | **+68** | **+0.77 pp** |
| | **Branches** | **2,918 / 3,619 (80.63%)** | **2,983 / 3,619 (82.43%)** | **+65** | **+1.80 pp** |

### Implementation, Historical Validation & Remediation Evidence

- **Historical Implementation Checkpoints (Original Slice 1–3 Scope)**:
  - Slice 1: `76e718006c2adc5953995d99bbfc1451dc8e63c1` (`MathFirst-Checkpoint: MF-AUDIT-002 1/3 critical-domain-invariants`)
  - Slice 2: `56880b3ff3da2c6e06840226ac236dafedba34bd` (`MathFirst-Checkpoint: MF-AUDIT-002 2/3 persistence-recovery-long-run`)
  - Slice 3: `3558f8cee7b3aad031459990276ff99d73312379` (`MathFirst-Checkpoint: MF-AUDIT-002 3/3 release-security-reset`)
- **Original Slice 1–3 Implementation Scope (Historical)**:
  - 3 added test files: `BroadWeaknessPolicyTests.cs`, `CurriculumInvariantPropertyTests.cs`, `ReleaseCliFailClosedContractTests.cs`.
  - 5 modified test files: `CurriculumUnlockPolicyTests.cs`, `DeterministicOperationSchedulerTests.cs`, `SqlitePersistenceConformanceTests.cs`, `PersistenceRecoveryAndLifecycleTests.cs`, `LongRunIndependentProgressionTests.cs`.
  - Focused P8 test suite: **155 passed**, 0 failed, 0 skipped.
  - Consolidated Review Verdict: `MF_AUDIT_002_REVIEW_APPROVED` (0 Blocker, 0 Major, 0 Minor, 0 Nit; 0 confirmed defects; 0 unresolved P0/P1 gaps).
- **Historical First Formal FULL_VALIDATION Attempt (Candidate `0e76bf907653cd1d3256854a53e0c77684787ad4`)**:
  - Candidate HEAD: `0e76bf907653cd1d3256854a53e0c77684787ad4`
  - Overall Verdict: `MF_AUDIT_002_FULL_VALIDATION_FAILED` (Historical)
  - Focused P8 Release Gate: 155 passed, 0 failed, 0 skipped.
  - Full Core Debug Gate: 2,299 passed, 0 failed, 0 skipped.
  - Full Core Release Gate: 2,298 passed, 1 failed, 0 skipped (`TesterApkPackagingContractTests.FailClosed_CliValidate_RejectsTesterProfile` failed with `ObjectDisposedException` on process-global `Console.Error`).
  - Normalized Cobertura Coverage Gate: 93.93% lines (8,330/8,868), 82.43% branches (2,983/3,619).
  - NuGet Vulnerability Audit: 0 known vulnerable packages.
  - Markdown Link & Anchor Audit: 36 documents, 297 relative file links, 1 relative fragment, 0 broken file links, 0 broken fragments.
  - Candidate Repository Immutability: PASS.
- **Validation Test-Infrastructure Remediation & Review**:
  - Remediated 4 test files (`AabPackagingScriptValidationTests.cs`, `ReleaseCliFailClosedContractTests.cs`, `TesterApkPackagingContractTests.cs`, `TesterApkWorkflowIntegrationTests.cs`) with shared xUnit non-parallel collection isolation.
  - Stabilization Focused Filter: **156 passed**, 0 failed, 0 skipped (5 consecutive runs).
  - Full Core Release: **2,299 passed**, 0 failed, 0 skipped (3 consecutive runs).
  - Remediation Review Verdict: `MF_AUDIT_002_VALIDATION_REMEDIATION_REVIEW_APPROVED` (0 Blocker, 0 Major, 0 Minor, 1 non-blocking NIT; 0 production defects).
- **Final Package-Wide Scope (Relative to Base `main@4ba870ad0bd6c516e74d2000a8f5c0878fb609a5`)**:
  - 11 test paths (3 added, 8 modified).
    - Added (3): `tests/MathFirst.Core.Tests/BroadWeaknessPolicyTests.cs`, `tests/MathFirst.Core.Tests/CurriculumInvariantPropertyTests.cs`, `tests/MathFirst.Core.Tests/ReleaseCliFailClosedContractTests.cs`.
    - Modified (8): `tests/MathFirst.Core.Tests/AabPackagingScriptValidationTests.cs`, `tests/MathFirst.Core.Tests/CurriculumUnlockPolicyTests.cs`, `tests/MathFirst.Core.Tests/DeterministicOperationSchedulerTests.cs`, `tests/MathFirst.Core.Tests/LongRunIndependentProgressionTests.cs`, `tests/MathFirst.Core.Tests/PersistenceRecoveryAndLifecycleTests.cs`, `tests/MathFirst.Core.Tests/SqlitePersistenceConformanceTests.cs`, `tests/MathFirst.Core.Tests/TesterApkPackagingContractTests.cs`, `tests/MathFirst.Core.Tests/TesterApkWorkflowIntegrationTests.cs`.
  - 8 documentation paths: `CHANGELOG.md`, `docs/BACKLOG.md`, `docs/CURRENT_WORK.md`, `docs/NEW_CHAT_BOOTSTRAP.md`, `docs/PROJECT_STATE.md`, `docs/ROADMAP.md`, `docs/TESTING.md`, `docs/V1_PRE_STEP55_REFINEMENT_PLAN.md`.
  - Total package changed paths: **19 paths**.
  - Test case growth: Pre-P8 Base 2,228 passed $\to$ Post-P8 2,299 passed (**+71 automated test cases**).
  - 0 production code changes, 0 tooling production code changes, 0 script changes, 0 configuration changes, 0 schema changes, 0 migrations, 0 runtime behavioral changes.
- **Exact-Candidate Formal FULL_VALIDATION Evidence (Candidate `cbbbd31ec00a1a2b55a4dea5b827761157a67a89`)**:
  - Candidate Commit SHA: `cbbbd31ec00a1a2b55a4dea5b827761157a67a89`
  - Final Validation Result: `MF_AUDIT_002_FULL_VALIDATION_PASSED`
  - Focused Console-Stabilization Filter: 156 passed, 0 failed, 0 skipped
  - Full Core Release Gate: 2,299 passed, 0 failed, 0 skipped (twice consecutively)
  - Full Core Debug Gate: 2,299 passed, 0 failed, 0 skipped
  - Normalized Cobertura Coverage Gate: 93.93% lines (8,330 / 8,868), 82.43% branches (2,983 / 3,619)
  - Windows Release Build: 0 warnings, 0 errors (`net10.0-windows10.0.19041.0`)
  - Android Release Compilation: 0 warnings, 0 errors (`net10.0-android36.0`, Target `Compile`)
  - NuGet Vulnerability Security Audit: 0 known vulnerable packages
  - Markdown Link & Anchor Audit: 36 documents, 297 relative file links, 0 broken
  - Candidate Diff Check: `git diff --check` PASS
  - Candidate Repository Immutability: PASS
- **Integration & Delivery Evidence**:
  - Pull Request #70 merged to `main` at merge commit `cc81242177dd75114934c3ad48b830c9ce87c70b` (Merge parent 1: `4ba870ad0bd6c516e74d2000a8f5c0878fb609a5`, Merge parent 2: `cbbbd31ec00a1a2b55a4dea5b827761157a67a89`).
  - Merged tree `7f30fd950e21098a5376ac7251e906d29db78879` is identical to validated candidate tree `7f30fd950e21098a5376ac7251e906d29db78879`.
  - Post-merge synchronization completed (`MF_AUDIT_002_POST_MERGE_SYNC_COMPLETED`) with clean working tree, clean index, and zero content drift.
  - Post-merge local `main` at `cc81242177dd75114934c3ad48b830c9ce87c70b`.
  - No new development package has been selected following P8.
  - Step 55 remains unauthorized; Build 4 does not exist.

### Evidence Boundary Principles

- All automated tests run offline against synthetic fixtures, source files, and isolated test environments.
- The merged content is Git-tree-identical to the exact candidate that passed `FULL_VALIDATION` (`7f30fd950e21098a5376ac7251e906d29db78879`).
- Automated tests do not constitute physical hardware verification or store publishing.
- **Release Boundaries**: P7 remains DEFERRED. Roadmap Step 55 remains **NOT EXECUTED / NOT AUTHORIZED**. Build 4 does **NOT EXIST**. Production packaging, signing, and store publication remain strictly unauthorized.

---

## 31. MF-CYBER-001 (Architectural Boundary, Calm Mode & Math Decoupling) Contracts & Reviewed Test Evidence

The bounded MF-CYBER-001 development package delivers the architectural boundary, user-selectable Calm Mode, post-commit combat dispatch, in-memory deduplication, navigation-recovery context preservation, and mathematical non-interference contracts across four implementation slices and one targeted navigation-recovery remediation.

### Verified Candidate Test Results (Reviewed Implementation Baseline)

- **Baseline before MF-CYBER-001**: 2,299 Core tests passing in Debug and Release (`MathFirst.Core.Tests` on `main@3d476dd2211e4bc00898bc8162ade4f22312effb`).
- **Full Core Test Suite (Debug)**: **2,390 passed**, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Full Core Test Suite (Release)**: **2,390 passed**, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Net Test Increase**: **+91 automated test cases** (zero skipped, zero failing).
- **Windows Compilation Matrix**:
  - `Configuration=Debug`: 0 warnings, 0 errors (`net10.0-windows10.0.19041.0`)
  - `Configuration=Release`: 0 warnings, 0 errors (`net10.0-windows10.0.19041.0`)
- **Android Compilation Matrix**:
  - `Configuration=Debug`: 0 warnings, 0 errors (`net10.0-android36.0`)
  - `Configuration=Release`: 0 warnings, 0 errors (`net10.0-android36.0`)
- **Final Review Verdict**: `MF_CYBER_001_FINAL_REVIEW_APPROVED` (Consolidated review, corrective evidence audit, and post-remediation review approved).

### Dedicated MF-CYBER-001 Test Suites & Coverage Categories

The package-wide net test increase of +91 automated test cases spans five newly introduced test suites (76 tests) and two modified test suites (+15 net tests) in `tests/MathFirst.Core.Tests/`. The six candidate test suites specifically exercising Cyber Defense boundary and Calm Mode contracts total 126 test cases:

1. **Cyber Defense Session State & Preference Contracts (`CyberDefenseSessionStateTests.cs`, 18 tests — new suite, +18 net)**:
   - Verifies default preference initialization (`mathfirst.cyber_defense_enabled` defaults to `true`).
   - Verifies lazy encounter instantiation and application-scoped singleton lifetime.
   - Verifies Calm Mode encounter state freezing without background ticks, simulations, or allocations.
   - Verifies Full Local Reset clearing encounter state and restoring default preferences.
   - Verifies Learning-Only reset preserving encounter state while retiring uncommitted context on next practice fact.

2. **Calm Mode Autonomous Practice & UI Decoupling Contracts (`CalmModeDecouplingContractTests.cs`, 13 tests — new suite, +13 net)**:
   - Verifies rendering isolation in `Home.razor`: complete omission of `CyberDefenseHud`, top-region combat visuals, combo badges, and combat styling in Calm Mode.
   - Verifies presentation of neutral localized solve heading `Practice_SolveHeading` in English, German, and Russian.
   - Verifies Practice header quick toggle enabling instantaneous mode switching without interrupting active arithmetic timing or fact state (Scenarios A–K).
   - Verifies independent mathematical practice flow under Calm Mode.

3. **Confirmed Combat Dispatch & Idempotence Contracts (`ConfirmedCombatAttemptDispatchTests.cs`, 28 tests — new suite, +28 net)**:
   - Verifies post-commit combat dispatch triggering combat mutations strictly after `Session.IsCurrentSubmissionCommitted` is `true` (Cases A–N).
   - Verifies in-memory deduplication by `SubmissionId` in `CyberDefenseSessionState` to prevent duplicate combat mutations upon replay or retry.
   - Verifies navigation-safe recovery context preservation via `PendingCombatContext` storing pre-persistence eligibility and critical-hit classification at submission time.
   - Verifies that pending combat dispatch survives Blazor component disposal and re-creation across Home $\to$ Settings $\to$ Home navigation.
   - Verifies learner persistence failure handling: combat dispatch is skipped if persistence fails, and retry dispatches correctly upon confirmed commit.

4. **Mathematical Non-Interference Regressions (`NonInterferenceRegressionTests.cs`, 8 tests — new suite, +8 net)**:
   - Verifies 100% mathematical domain authority: combat state never alters arithmetic fact selection, difficulty, correctness grading, FSRS-6 spaced repetition, or band progression (paired 100-attempt and 120-turn simulations).
   - Verifies exact FSRS-6 stability, difficulty, and review interval equivalence between Cyber Defense and Calm Mode.
   - Verifies active thinking time separation: active response latency strictly excludes combat presentation or animation overhead.
   - Verifies Learner Store Schema V9 protection: zero schema changes, zero database migrations, zero column additions.
   - *(Note: Distinct from the 6 pre-existing tests in `TelemetryNonInterferenceRegressionTests.cs` from prior packages).*

5. **Cyber Defense UI & Interaction Contracts (`CyberDefenseUiContractTests.cs`, 50 tests — 40 baseline, +10 net)**:
   - Verifies Settings toggle card integration and binding with `ICyberDefenseModePreferences`.
   - Verifies localized string parity across English, German, and Russian for all new mode selection controls and labels.
   - Verifies accessibility labels and focus behavior across mode switching controls.

6. **Lower Math Area Layout Contract Tests (`LowerMathAreaLayoutContractTests.cs`, 9 tests — new suite, +9 net)**:
   - Verifies positional stability of the numeric keypad, arithmetic typography, and answer input area.
   - Verifies source-level CSS and component layout contracts ensuring lower math area geometry is isolated from combat HUD mutations, themes, reduced motion, and viewport height variations.

7. **Reset Coordinator Integration Contracts (`AppResetCoordinatorTests.cs`, 8 tests — 3 baseline, +5 net)**:
   - Verifies Full Local Reset integration clearing `CyberDefenseSessionState` encounter, deduplication history, and resetting mode preferences to default.
   - Verifies learning-only reset isolation preserving encounter state and mode preferences.

### Distinct Test Methodology & Evidence Boundaries

MathFirst maintains strict distinctions between testing tiers:

- **Unit Tests**: Isolated domain tests (`CyberDefenseSessionStateTests`, `ConfirmedCombatAttemptDispatchTests`) running in-memory with deterministic clocks and synthetic fixtures.
- **Behavioral Integration Tests**: Multi-component interaction tests (`CalmModeDecouplingContractTests`, `NonInterferenceRegressionTests`) verifying `TrainingSession`, `CyberDefenseSessionState`, and preferences.
- **Real SQLite Integration Tests**: Persistence tests executing against real isolated SQLite instances verifying transaction atomicity, Schema V9 integrity, and rollback behavior.
- **Razor/CSS Source-Contract Tests**: Static analysis and DOM contract suites (`CyberDefenseUiContractTests`, `LowerMathAreaLayoutContractTests`) validating component markup, CSS selector invariants, and localization resources. *Source-contract tests do NOT validate physical screen geometry or pixel rendering.*
- **Platform Builds**: Compilation matrix verification on Windows (`net10.0-windows10.0.19041.0` Debug/Release) and Android (`net10.0-android36.0` Debug/Release) confirming 0 warnings and 0 errors.
- **Physical-Device Runtime Tests**: Manual or automated testing on physical hardware. *The candidate on `feat/mf-cyber-001-calm-mode-slice1` has NOT yet been validated on a physical device.*
- **Formal Validation Gate**: *Passing prior test suites during implementation and review does NOT replace the formal `FULL_VALIDATION` gate required for the final candidate commit.*

---

## 32. MF-CYBER-003 (Persistent Gameplay Store and Idempotent Submission Consumer) Contracts & Test Evidence

The bounded MF-CYBER-003 development package delivers dedicated Gameplay SQLite persistence (`mathfirst_gameplay.db`, Schema V1), an idempotent committed-attempt submission consumer with read-only Learner Store evidence verification, crash-safe Full Local Reset with reset epoch fencing, monotonic learner store revision remediation, an authoritative HUD ViewModel projected from persistent run state, and runtime integration across six implementation slices and one reset safety remediation.

### Verified Final Candidate Validation Evidence (Candidate `b5cf736e1e894f2b6debeb94a1e93b82504f65b5`)

The formal exact-candidate validation for MF-CYBER-003 was executed and passed on candidate commit `b5cf736e1e894f2b6debeb94a1e93b82504f65b5` with verdict `MF_CYBER_003_FULL_VALIDATION_PASSED`. The package was subsequently merged to `main` via PR #76 at merge commit `8707b96959de13707aa8dea53ac09af8556d1678` (`MF_CYBER_003_POST_MERGE_SYNC_COMPLETED`).

- **Baseline on `main` (post-PR #74 / PR #75)**: 2,833 Core tests passing in Debug and Release (`MathFirst.Core.Tests`).
- **Full Core Test Suite (Debug)**: **2,982 passed**, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Full Core Test Suite (Release)**: **2,982 passed**, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Net Test Increase**: **+149 automated test cases** across 7 new and modified test suites (0 failed, 0 skipped).
- **Windows Compilation Matrix**:
  - `Configuration=Debug`: 0 warnings, 0 errors (`net10.0-windows10.0.19041.0`)
  - `Configuration=Release`: 0 warnings, 0 errors (`net10.0-windows10.0.19041.0`)
- **Android Compilation Matrix (Target `Compile`)**:
  - `Configuration=Debug`: 0 warnings, 0 errors (`net10.0-android36.0`)
  - `Configuration=Release`: 0 warnings, 0 errors (`net10.0-android36.0`)
- **NuGet Vulnerability Security Audit**: 0 known vulnerabilities across 6 projects.
- **Markdown Link & Anchor Audit**: 38 documents, 308 relative file links, 1 fragment, 0 broken.
- **Diff Whitespace Hygiene**: `git diff --check` PASS (clean).
- **Candidate Repository Immutability**: PASS (working tree clean, HEAD immutable).
- **Consolidated Review Verdict**: `MF_CYBER_003_PACKAGE_REVIEW_PASS` (0 BLOCKER code defects, 0 material MAJOR code defects, 4 report discrepancies corrected, 3 nonblocking NIT observations recorded).
- **Post-Merge Synchronization**: `MF_CYBER_003_POST_MERGE_SYNC_COMPLETED` (merged via PR #76 at merge commit `8707b96959de13707aa8dea53ac09af8556d1678`).

### Formal Validation & Remediation History

1. **Initial Validation Attempt (`MF_CYBER_003_FULL_VALIDATION_FAILED`)**:
   - Initial exact-candidate validation on commit `bf3df86ea21e4a11bcee762da8fcd11fb45892bf` passed all automated test suites and compiler builds, but failed on repository whitespace hygiene (`git diff --check`).
   - A single redundant blank line at EOF in `tests/MathFirst.Core.Tests/CyberDefense/SqliteGameplayStoreReceiptLedgerTests.cs` caused the failure.
2. **Whitespace Remediation Checkpoint (`8b7721a4f334ab83e58e7f5f54500137687ede50`)**:
   - The trailing blank line was removed and committed at checkpoint `8b7721a` with verdict `MF_CYBER_003_VALIDATION_WHITESPACE_REMEDIATION_PASS`.
3. **Candidate Tracking Documentation Checkpoint (`b5cf736e1e894f2b6debeb94a1e93b82504f65b5`)**:
   - Tracked validation remediation history and updated candidate documentation before re-validation.
4. **Final Exact-Candidate Validation (`MF_CYBER_003_FULL_VALIDATION_PASSED`)**:
   - Full exact-candidate re-validation executed cleanly on candidate `b5cf736e1e894f2b6debeb94a1e93b82504f65b5` with zero failures across all gates.
5. **Post-Merge Documentation Validation Attempt (`MF_CYBER_003_POST_MERGE_DOCS_FULL_VALIDATION_FAILED`)**:
   - Following PR #76 merge (`8707b96959de13707aa8dea53ac09af8556d1678`), post-merge documentation reconciliation candidate `41e74c9a697dd6ddf1d3cf254259779bb6f7b1ec` on branch `docs/mf-cyber-003-postmerge-reconciliation` underwent formal validation.
   - Result: `MF_CYBER_003_POST_MERGE_DOCS_FULL_VALIDATION_FAILED`.
   - Core Debug Suite: 2,981 passed, 1 failed, 0 skipped (`MathFirst.Core.Tests`).
   - Core Release Suite: 2,982 passed, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
   - Failing test: `SameDurableState_ProducesSameNextSelectionAfterColdRestart` in `tests/MathFirst.Core.Tests/AdaptiveLearningPolicyFinalRegressionTests.cs`.
   - Failure cause: Unsafe raw `File.Copy` snapshot assumption in SQLite WAL mode. When creating a secondary test database from an active WAL database, raw `File.Copy` only copied the primary database file without transferring active or pending uncheckpointed WAL frames from the `-wal` file, causing state discrepancy on cold restart. Remediated under PR #77.

### Dedicated MF-CYBER-003 Test Suites & Coverage Categories

The package-wide net test increase of +149 automated test cases spans seven new and modified test suites in `tests/MathFirst.Core.Tests/`:

1. **Dedicated Gameplay SQLite Store Schema V1 Contracts (`SqliteGameplayStoreTests.cs`, new suite)**:
   - Verifies SQLite Schema V1 migration runner creating all 6 tables (`gameplay_schema_info`, `gameplay_progression`, `gameplay_run_state`, `gameplay_receipt_ledger`, `gameplay_pending_intent`, `gameplay_reset_intent`).
   - Verifies connection factory isolation, table initialization, and WAL / `synchronous=NORMAL` PRAGMA configuration.
   - Verifies complete isolation from the Learner Store: zero migrations or DDL mutations to Learner Schema V9.

2. **Durable Receipt Ledger & Pending Intent Recovery Contracts (`SqliteGameplayStoreLedgerAndIntentTests.cs`, new suite)**:
   - Verifies pending intent persistence and query retrieval by `SubmissionId`.
   - Verifies startup crash recovery (`RecoverPendingIntentsAsync`) replaying pending submissions in deterministic `PracticePosition` order.
   - Verifies atomic transaction commit updating run state, advancing `gameplay_progression.store_revision`, inserting immutable ledger receipts, and purging staged intents.
   - Verifies transaction rollback: simulated disk/database failures abort without partial writes to receipt ledger or run state.

3. **Application Idempotent Submission Consumer Contracts (`CyberDefenseSubmissionConsumerTests.cs`, new suite)**:
   - Verifies authoritative read-only Learner Store evidence lookup (`ILearnerStore.GetCommittedAttemptEvidenceAsync`).
   - Verifies fail-closed rejection when learner attempt evidence is missing, uncommitted, or corrupt.
   - Verifies idempotent submission consumption: duplicate `SubmissionId` inputs return the existing receipt without applying redundant combat damage or state mutations.
   - Verifies deterministic pure-domain state machine evaluation via `CyberDefenseStateMachine.ApplyAttempt`.
   - Verifies atomic receipt insertion recording attempt details, transition outcome, and monotonic revision.

4. **Crash-Safe Reset Coordination & Epoch Fencing Contracts (`CyberDefenseResetCoordinationTests.cs`, new suite)**:
   - Verifies two-phase crash-safe Full Local Reset across separate Learner and Gameplay databases.
   - Verifies `gameplay_reset_intent` staging with `synchronous=FULL` durability.
   - Verifies monotonic `reset_epoch` advancement (starting at 0; incrementing to 1, 2, ... on subsequent resets).
   - Verifies reset epoch fencing: pre-reset attempt submissions and pending intents staged under older epochs are permanently rejected.

5. **Learner Store Monotonic Reset Safety Contracts (`SqliteLearnerStoreResetSafetyTests.cs`, new suite / Slice 4 Remediation)**:
   - Verifies `SqliteLearnerStore.ResetLearningProgressAsync` advances learner `store_revision` monotonically across reset operations.
   - Verifies ABA collision defense: prevents pre-reset attempt evidence from matching post-reset changeset revisions or resurrecting stale state.

6. **Authoritative HUD ViewModel Projection Contracts (`CyberDefenseHudViewModelTests.cs`, new suite)**:
   - Verifies `CyberDefenseHudViewModel` projecting HUD state directly from persistent run state (`CurrentSector`, `NormalOpponentsTotal`, `NormalOpponentsDefeated`, `SectorBossDefeated`, `PlayerCurrentHp`, `PlayerMaxHp`, `CurrentOpponentKind`, `CurrentOpponentCurrentHp`, `CurrentOpponentMaxHp`).
   - Verifies Calm Mode suppression: freezes combat presentation, suppresses combat transitions, and yields `CyberDefenseReceiptKind.CalmModeSuppressed`.
   - Verifies prototype double-dispatch removal: combat state is updated exclusively through the committed submission consumer.

7. **End-to-End Integration & Concurrency Regression Contracts (`CyberDefenseEndToEndIntegrationTests.cs`, new suite)**:
   - Verifies end-to-end attempt submission lifecycle from presentation to learner persistence, consumer execution, gameplay commit, and HUD view model update.
   - Verifies crash recovery simulation: uncommitted pending intents are safely resolved upon restart.
   - Verifies mode switching concurrency and rapid practice state synchronization.
   - Verifies UI and CSS structural contracts ensuring layout stability and preventing visual artifacts.

### Thirteen Verified Test Categories

The MF-CYBER-003 verification matrix covers 13 distinct functional and safety categories:
1. **Schema V1 Initialization & Table Creation**: Dedicated database initialization without touching Learner Schema V9.
2. **Pending Intent Staging & Query**: Durable staging of submission intents prior to combat execution.
3. **Startup Recovery & Deterministic Ordering**: Crash recovery replay ordered monotonically by `PracticePosition`.
4. **Idempotent Deduplication**: Duplicate submissions return existing receipt with zero double-damage or state drift.
5. **Read-Only Learner Evidence Verification**: Strict dependency on authoritative learner commit proof.
6. **Atomic Transaction Boundary**: Atomic updates to run state, store revision, receipt ledger, and intent purge.
7. **Two-Phase Crash-Safe Reset**: Resilient full reset coordination across dual independent databases.
8. **Reset Epoch Fencing**: Monotonic reset epoch fencing pre-reset submissions from post-reset execution.
9. **Monotonic Learner Revision Advancement**: Remediation preventing ABA changeset collisions upon reset.
10. **Calm Mode Isolation & Suppression**: Complete suppression of combat mutations and clean receipt logging.
11. **Authoritative HUD ViewModel Projection**: Direct derivation of UI presentation from durable run state.
12. **Mode-Switching & State Concurrency**: Race-free synchronization during active rapid practice.
13. **Multi-Target Compilation**: Warning-free compilation on Windows Desktop and Android compile targets.

### Corrected Slice 6 Report Discrepancies

The consolidated package review identified and corrected four factual inaccuracies in the prior Slice 6 implementation report:
1. **Correct Answer Base Damage**:
   - *Reported Claim*: Stated that a rapid correct answer deals 2 damage to the opponent.
   - *Verified Invariant*: The actual domain baseline established in `CyberDefenseCombatPolicy` is **1 base damage** per correct answer. Additional damage modifiers and critical strikes are not part of the base attack contract in MF-CYBER-003.
2. **Reset Epoch Counter Monotonicity**:
   - *Reported Claim*: Stated that Full Local Reset returns the reset epoch to 0.
   - *Verified Invariant*: The reset epoch starts at 0 upon initial database creation and **increments monotonically** upon each reset (first reset $\to$ epoch 1, second reset $\to$ epoch 2, etc.), ensuring absolute epoch fencing against stale submissions.
3. **HUD Shields and Streaks Absence**:
   - *Reported Claim*: Stated that the HUD persists and displays shield and streak counters.
   - *Verified Invariant*: Shields, Firewall, and Streaks/Overdrive belong to future roadmap packages (MF-CYBER-005 / MF-CYBER-006). The implemented MF-CYBER-003 HUD displays strictly Player HP, Sector progress, and Opponent HP.
4. **Overdrive Reset on Incorrect Answer**:
   - *Reported Claim*: Stated that incorrect answers reset the Overdrive meter.
   - *Verified Invariant*: Overdrive mechanics are not part of MF-CYBER-003; incorrect answers in MF-CYBER-003 inflict counter-damage to the player (4 damage for normal opponents, 6 for boss opponents) without referencing Overdrive.

### Test Governance & Evidence Boundaries

- **Test-Driven Development (TDD) Context**: TDD is an authoring workflow discipline applied during implementation slices. It is not an ex-post mechanical mandate for an already-implemented, reviewed candidate undergoing documentation reconciliation or release qualification.
- **Exact Metrics Boundary**: The exact test metrics (2,982 passed in Debug and Release) and compiler passes belong to validated candidate `b5cf736e1e894f2b6debeb94a1e93b82504f65b5`. No separate full test execution was run or claimed on merge commit `8707b96959de13707aa8dea53ac09af8556d1678`.
- **Tree Identity**: The merged `main` commit tree (`7b457784740182be4be4b4db700ddc8af8b6a9cc`) is Git-tree-identical to the validated candidate tree (`7b457784740182be4be4b4db700ddc8af8b6a9cc`).
- **Android Target Compile Boundary**: Android compilation matrix verification targets the `Compile` target only; it does not constitute APK packaging, alignment, signing, or device installation.
- **No Physical Hardware Verification**: Compilation success and automated unit/integration test passes do not constitute manual physical-device validation. No physical device testing was performed for MF-CYBER-003.
- **Offline & Synthetic Invariants**: All automated tests execute offline against synthetic fixtures, in-memory models, and temporary isolated SQLite databases, in strict accordance with MathFirst privacy and testing invariants. Real learner data is never accessed.
- **Release Boundaries**: MF-CYBER-003 merge into `main` does not constitute an application release. Step 55 remains **NOT EXECUTED / NOT AUTHORIZED**. Build 4 does **NOT EXIST**.

---

## 33. SQLite WAL Cold-Restart Test-Fixture Remediation (PR #77) Contracts & Test Evidence

Following the validation failure of historical post-merge documentation candidate `41e74c9a697dd6ddf1d3cf254259779bb6f7b1ec`, an isolated test-infrastructure remediation was executed on branch `fix/mf-learn-wal-cold-restart-fixture` to eliminate the non-deterministic test fixture snapshot defect in `tests/MathFirst.Core.Tests/AdaptiveLearningPolicyFinalRegressionTests.cs`.

### Verified Remediation Candidate Validation Evidence (Commit `c4d1b919fc1176907e68f680b5d943f8230205cb`)

The formal exact-candidate validation for the WAL fixture remediation was executed and passed on candidate commit `c4d1b919fc1176907e68f680b5d943f8230205cb` with verdict `MF_CYBER_003_WAL_FIX_FULL_VALIDATION_PASSED`. The remediation was subsequently merged into `main` via PR #77 at merge commit `231bd04c43534f4be6df4385df2d6a2fb3f70338` (merged tree `26bbe84f3c5bd5efcbd54d3d7df9b31e3b0d75d1`, Git-tree-identical to the validated candidate tree).

- **Baseline on `main` (post-PR #76)**: 2,982 Core tests passing in Debug and Release (`MathFirst.Core.Tests`).
- **Full Core Test Suite (Debug)**: **2,983 passed**, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Full Core Test Suite (Release)**: **2,983 passed**, 0 failed, 0 skipped (`MathFirst.Core.Tests`).
- **Net Test Increase**: **+1 net automated test case** across 1 modified test file (`tests/MathFirst.Core.Tests/AdaptiveLearningPolicyFinalRegressionTests.cs`, 133 insertions, 2 deletions).
- **Windows Compilation Matrix**:
  - `Configuration=Debug`: 0 warnings, 0 errors (`net10.0-windows10.0.19041.0`)
  - `Configuration=Release`: 0 warnings, 0 errors (`net10.0-windows10.0.19041.0`)
- **Android Compilation Matrix (Target `Compile`)**:
  - `Configuration=Debug`: 0 warnings, 0 errors (`net10.0-android36.0`)
  - `Configuration=Release`: 0 warnings, 0 errors (`net10.0-android36.0`)
- **NuGet Vulnerability Security Audit**: 0 known vulnerabilities across 6 projects.
- **Diff Whitespace Hygiene**: `git diff --check` PASS (clean).
- **Validation Verdict**: `MF_CYBER_003_WAL_FIX_FULL_VALIDATION_PASSED`.
- **Merge Commit**: `231bd04c43534f4be6df4385df2d6a2fb3f70338` (PR #77, merged at 2026-10-09T21:05:44Z).

### Remediated Fixture Mechanics & Regression Tests

1. **Deterministic SQLite Database Snapshotting (`SnapshotDatabaseAsync`)**:
   - Replaced the unsafe raw `File.Copy` snapshot assumption in `AdaptiveLearningPolicyFinalRegressionTests` with explicit SQLite backup API snapshotting (`SnapshotDatabaseAsync`, calling `source.BackupDatabase(destination)`).
   - Guarantees that active and uncheckpointed WAL frames are completely and safely transferred to the destination database file before the connection is closed, eliminating cold-restart data loss in WAL mode.
2. **Dedicated WAL Snapshot Regression Test**:
   - Added regression test `SqliteDatabaseSnapshot_PreservesCommittedRows_WhenSourceHasUncheckpointedWal`.
   - Configures a database with WAL mode and `PRAGMA wal_autocheckpoint = 0`, commits fixture rows, verifies uncheckpointed WAL presence, snapshots to a destination database, and asserts 100% row preservation.
3. **Hardened Cold-Restart Invariant Verification**:
   - Hardened `SameDurableState_ProducesSameNextSelectionAfterColdRestart`.
   - Asserts equivalence across cold restart for: `PracticePosition` (50), `StoreRevision`, per-operation accepted attempt counts, per-operation band indices, positioned correct attempt counts, item states count, and exact next-selection identity (`scheduledOp`, `fact.Id`, `opOrdinal`, `requestedRole`).
   - Note: The regression test name is `SqliteDatabaseSnapshot_PreservesCommittedRows_WhenSourceHasUncheckpointedWal` (not `DeterministicSnapshot_PreservesWalRowsAcrossRestart`).

### Test Governance & Evidence Boundaries

- **Exact Metrics Attribution**: The 2,983-test evidence belongs strictly to the exact WAL-fix validation candidate `c4d1b919fc1176907e68f680b5d943f8230205cb` (and the tree-identical PR #77 merge commit `231bd04c43534f4be6df4385df2d6a2fb3f70338`).
- **No Separate Post-Merge Full Test Run**: No separate post-merge full test execution was run or claimed on merge commit `231bd04c43534f4be6df4385df2d6a2fb3f70338`; tree identity with the validated candidate guarantees test equivalence.
- **Historical Validation Failure Preserved**: The historical documentation validation failure verdict (`MF_CYBER_003_POST_MERGE_DOCS_FULL_VALIDATION_FAILED` on commit `41e74c9a697dd6ddf1d3cf254259779bb6f7b1ec`) is preserved unchanged as historical fact.
- **No Production Code or Schema Changes**: PR #77 is strictly test-infrastructure hardening. Learner Store Schema V9 and Gameplay Store Schema V1 remain unchanged with zero DDL migrations.
- **Pending Validation for Current Documentation Candidate**: Current documentation reconciliation candidate on continuation branch `docs/mf-cyber-003-postmerge-reconciliation-v2` has not yet undergone formal `FULL_VALIDATION`. That validation will occur in a later separate lifecycle operation following review and commit.

---

## 34. MF-CYBER-005 (XP Economy, Player Level Curve, and Upgrade Terminal) Contracts & Test Evidence

Following the completion, review, candidate documentation reconciliation (`fc1509e`), validation remediation (`70c8e97`), formal validation (`MF_CYBER_005_FULL_VALIDATION_PASS`), and merge into `main` via PR #82 (`7325736f363680e20d363e898c3a8ae45e0dc038`; validated candidate `70c8e97e894f8a6192d1397d7adb674411241778`), the test suite for `MF-CYBER-005` encompasses 22 affected test files (18 added, 4 modified) in `tests/MathFirst.Core.Tests/CyberDefense/` containing 560 declared test methods across `[Fact]` (489) and `[Theory]` (71), representing 408 net added test methods and 178 net added `[InlineData]` parameter rows over the PR #80 baseline (3,736 Core tests total in Debug and Release) across unit, property, persistence, view-model, and component contract suites.

### Verified Test Suites & Verification Scope

1. **Domain Economy, Level, and Opponent Tracking Tests**:
   - `CyberDefenseEconomyPolicyTests.cs`: Verifies XP allocation for correct attempts (6 XP), incorrect attempts (1 XP), normal enemy defeat bonus (1 XP per attack dealt), and boss enemy defeat bonus (2 XP per attack dealt plus 10 XP completion milestone).
   - `PlayerLevelCurveTests.cs`: Verifies monotonic player level derivation across XP thresholds: per-level XP delta $\Delta\text{XP}(\text{level}) = \lceil 80 + 24 \cdot (\text{level} - 1)^{0.75} \rceil$ for $\text{level} \le 100$, and $\Delta\text{XP}(\text{level}) = \lceil 834 + 160 \cdot \log_2(\text{level} / 100) \rceil$ for $\text{level} > 100$, with cumulative thresholds $\text{Threshold}(1) = 0$ and $\text{Threshold}(L) = \sum_{k=1}^{L-1} \Delta\text{XP}(k)$ for $L \ge 2$, Skill Point awards ($SP = \text{Level} - 1$), and immutable `PlayerLevelProgress` metrics (level, current cumulative XP, threshold range $[\text{Threshold}(L), \text{Threshold}(L+1))$, progress ratio, remaining XP).
   - `CyberDefenseProgressionRewardTests.cs`: Verifies reward receipt emission, executed attack count provenance propagation, and reward ledger updates upon encounter transitions.
   - `OpponentExecutedAttackTrackingTests.cs`: Verifies tracking of executed attacks on opponents across combat turns, counter-attacks, defeat bonus calculations, and persistence rehydration.
   - `CyberDefenseRunStateInvariantTests.cs` (modified): Verifies domain invariants on `CyberDefenseRunState`, including non-negative `opponent_executed_attacks`, valid `OpponentEncounterProvenance` values, constructor guard clauses, and value equality.
   - `CyberDefenseStateMachineTests.cs` (modified): Verifies pure static `CyberDefenseStateMachine.ApplyAttempt` transitions, accounting for opponent executed attacks during normal combat, counter-damage on incorrect answers, and terminal snapshot recording.

2. **Attack Upgrade Policy Tests**:
   - `CyberDefenseAttackUpgradePolicyTests.cs`: Verifies attack upgrade formula $D(\text{rank}) = 1 + \text{rank}$ starting at base damage 1, step-logarithmic upgrade costs evaluated on the rank being purchased $C(\text{nextRank}) = 1 + \lfloor \log_2(\text{nextRank}) \rfloor$ (e.g. next rank 1 → 1 SP, 2–3 → 2 SP, 4–7 → 3 SP, 8–15 → 4 SP, 16 → 5 SP), cumulative SP calculation, and validation guards against negative ranks or invalid progressions.
   - `AttackUpgradeContractTests.cs`: Verifies domain-level purchase eligibility, snapshot serialization, and rank boundary contracts.

3. **SQLite Gameplay Persistence & Migration Tests**:
   - `SqliteGameplayStoreSchemaV2MigrationTests.cs`: Verifies schema upgrade from V1 to V2, adding `opponent_executed_attacks INTEGER NOT NULL DEFAULT 0 CHECK (opponent_executed_attacks >= 0)` to `gameplay_run_state`, and column preservation across fresh initialization.
   - `SqliteGameplayStoreSchemaV3MigrationTests.cs`: Verifies schema upgrade from V2 to V3, adding `opponent_encounter_provenance TEXT NOT NULL DEFAULT 'Authoritative' CHECK (opponent_encounter_provenance IN ('Authoritative', 'UnverifiedLegacy'))` to `gameplay_run_state`.
   - `SqliteGameplayStoreSchemaV4MigrationTests.cs`: Verifies schema upgrade from V3 to V4, adding progression columns to `gameplay_progression` (`cumulative_xp`, `player_level`, `earned_sp`, `spent_sp`, `available_sp`, `attack_rank`, `economy_version`, and the `CHECK (earned_sp = spent_sp + available_sp)` invariant constraint) and `effective_attack_damage INTEGER NOT NULL DEFAULT 1 CHECK (effective_attack_damage >= 1)` to `gameplay_pending_intent`.
   - `SqliteGameplayStoreExactlyOnceProgressionTests.cs`: Verifies exactly-once XP settlement, deduplication across replayed attempt submissions, and receipt ledger consistency.
   - `SqliteGameplayStorePendingIntentAndConsumerTests.cs` (modified): Verifies staging of `effective_attack_damage` in pending intents and consumption by `CyberDefenseSubmissionConsumer`.

4. **Purchase Transaction and Concurrency Tests**:
   - `SqliteGameplayStoreAttackPurchaseTests.cs`: Verifies `PurchaseAttackUpgradeAsync` atomic transactions, SP deduction, rank increment, store revision bump, and error handling for insufficient SP or invalid initial state.
   - `SqliteGameplayStoreConcurrencyTests.cs`: Verifies optimistic rank checking, store revision conflict rejection, and concurrent purchase attempt isolation ensuring no double-spend or state corruption occurs.

5. **Reset Epoch and Store Revision Tests**:
   - `CrashSafeResetAndEpochFencingTests.cs` (modified): Verifies two-phase crash-safe reset coordination, monotonic `reset_epoch` advancement, and fencing of pre-reset pending purchases and attempts from executing against post-reset state.
   - `CyberDefenseCrashRecoveryContractTests.cs`: Verifies pending intent recovery on startup, reconciling staged effective attack damage and progression state after simulated process termination.

6. **Question-Bound Damage Tests**:
   - `CyberDefenseQuestionBoundAttackDamageTests.cs`: Verifies that attack damage is bound at question presentation via `CombatCoordinator.GetOrBindEffectiveAttackDamageAsync(Session.FactInstanceRevision)`. Mid-question upgrades apply only to subsequent questions, while the current question's damage remains fixed.
   - `AuthoritativeCombatDamageActivationTests.cs`: Verifies end-to-end integration between question-bound damage in `CyberDefenseCombatCoordinator`, staging in `gameplay_pending_intent`, and consumption in `CyberDefenseStateMachine.ApplyAttempt`.

7. **UpgradeTerminalViewModel Tests**:
   - `UpgradeTerminalViewModelTests.cs`: Verifies `UpgradeTerminalViewModel` state projection, reactive property notifications, progression metrics derivation, affordability evaluations, purchase command execution, and error handling for failed transactions.

8. **Upgrade Terminal Component Contract Tests**:
   - `UpgradeTerminalComponentContractTests.cs`: Verifies Razor component markup, structural DOM hierarchy, dialog accessibility attributes (`role="dialog"`, `aria-modal="true"`, `aria-labelledby`, `aria-describedby`), Escape key dismissal, backdrop dismissal, keyboard button focus states, and complete localization across English, German, and Russian.
   - Verifies Slice 6D.2 modal header isolation remediation: `mathfirst-header` element receives dynamic bindings `inert="@(_isUpgradeTerminalOpen ? true : null)"` and `aria-hidden="@(_isUpgradeTerminalOpen ? "true" : null)"` when the terminal is open, and mode toggle is disabled.

9. **UpgradeTerminalHomeIntegrationTests & Lifecycle Tests**:
   - `UpgradeTerminalHomeIntegrationTests.cs`: Verifies pause-safe Home integration:
     - Opening terminal via `OpenUpgradeTerminalAsync` synchronously calls `Session.PauseItemTiming()`, freezing active interaction timing so modal dwell time does not contaminate math response latency.
     - Closing terminal via `CloseUpgradeTerminal` / `CloseUpgradeTerminalCore` calls `Session.ResumeItemTiming()` only when returning to active running practice awaiting answer.
     - Unsubmitted partial input and fact instance revision (`Session.FactInstanceRevision`) are strictly preserved across terminal open/close cycles.
     - Mode toggle is disabled while terminal is open.

### Explicit Evidence Boundaries

1. **Domain Policy Verification**: Pure domain unit and property tests verify mathematical policies (`CyberDefenseEconomyPolicy`, `CyberDefenseLevelPolicy`, `CyberDefenseAttackUpgradePolicy`, `PlayerLevelProgress`). They do not execute SQLite database engines, file I/O, or UI rendering.
2. **SQLite Transactional Persistence Verification**: SQLite persistence tests verify transactional atomicity, schema migrations V1 $\to$ V4, optimistic concurrency, and epoch fencing against temporary isolated disk/in-memory SQLite instances. They do not simulate OS crashes or physical flash storage corruption.
3. **TrainingSession Timing Verification**: Integration tests verify that `Session.PauseItemTiming()` and `Session.ResumeItemTiming()` properly segment active math response latency and preserve partial input.
4. **Razor Source-Contract Verification**: Component tests inspect Razor source and markup structure via contract tests. They verify DOM attributes, ARIA tags, and CSS classes statically.
5. **Test-Local Coordinator Verification**: Test-local refresh coordinator tests verify event publication and subscription semantics without executing the full MAUI/Blazor hosting runtime or `Home.razor` Blazor rendering engine.
6. **Physical Device & WebView Boundary**: WebView keyboard focus management, focus trapping, and screenreader announcement behavior remain unverified on physical hardware devices or emulators. Formal manual physical-device validation has not been performed for MF-CYBER-005.
7. **Learner Store Schema V9 Boundary**: Learner Store Schema V9 is completely untouched; 0 DDL migrations were introduced to `mathfirst_learner.db`. FSRS-6 spaced repetition, attempt history, and band progression remain completely decoupled from gameplay progression.
8. **Formal Validation Status**: Formal exact-candidate `FULL_VALIDATION` passed (`MF_CYBER_005_FULL_VALIDATION_PASS`) on validated candidate HEAD `70c8e97e894f8a6192d1397d7adb674411241778` prior to PR creation and merge. All formal validation gates passed:
   - **Gate 1 (Core Debug)**: `dotnet test tests/MathFirst.Core.Tests/MathFirst.Core.Tests.csproj -c Debug` — Result: 3,736 passed, 0 failed, 0 skipped; exit 0.
   - **Gate 2 (Core Release)**: `dotnet test tests/MathFirst.Core.Tests/MathFirst.Core.Tests.csproj -c Release` — Result: 3,736 passed, 0 failed, 0 skipped; exit 0.
   - **Gate 3 (Windows Release)**: `dotnet build src/MathFirst.App/MathFirst.App.csproj -c Release -f net10.0-windows10.0.19041.0` — Result: exit 0, zero warnings, zero errors.
   - **Gate 4 (Android Release Compile)**: `dotnet build src/MathFirst.App/MathFirst.App.csproj -c Release -f net10.0-android36.0 -t:Compile` — Result: exit 0, zero warnings, zero errors.
   - **Gate 5 (NuGet Security Audit)**: `dotnet list MathFirst.slnx package --vulnerable --include-transitive` — Result: exit 0, zero known vulnerable packages.
   - **Gate 6 (Markdown Relative-Link Audit)**: Read-only ad-hoc PowerShell audit — Result: 38 documentation files, 308 relative links, zero broken links; exit 0.
   - **Gate 7 (Git Diff and Whitespace Integrity)**: `git diff --check origin/main...HEAD` — Result: exit 0, no whitespace errors.
   Following validation, PR #82 was opened, reviewed, and merged into `main` at `7325736f363680e20d363e898c3a8ae45e0dc038` on 2026-10-13, followed by `POST_MERGE_SYNC_COMPLETED`, and post-merge documentation reconciliation was merged into `main` via PR #83 (`7ea0cd778469900bec28973472d5a46ed5654bba`).
   - **No Separate Post-Merge Full Test Run**: No separate post-merge full test execution was run or claimed on merge commit `7325736f363680e20d363e898c3a8ae45e0dc038`; tree identity with the validated candidate guarantees test equivalence.
   - **Release Boundaries**: MF-CYBER-005 merge into `main` does not constitute an application release. Step 55 remains **NOT EXECUTED / NOT AUTHORIZED**. Build 4 does **NOT EXIST**.
9. **Review History**: Consolidated package review was conducted with mandatory findings (`MF_CYBER_005_CONSOLIDATED_REVIEW_CHANGES_REQUIRED`), resolved in Slice 6D.2 (`SLICE_6D2_REVIEW_PASS`, checkpoint commit `798466f7327efd9f60faeae482a467043d8c408b`); candidate documentation review passed (`MF_CYBER_005_DOCUMENTATION_REVIEW_PASS`) in commit `fc1509e`, with validation trailing-blank-line remediation applied in commit `70c8e97`. Tracking Issue #81 remains OPEN pending separate authorized issue operations.

---

## 35. MF-CYBER-006 (Firewall Shield Mechanics & Fair Beginner Assistance) Contracts & Targeted Test Evidence

Package `MF-CYBER-006` ([Issue #85](https://github.com/Tachiguro/MathFirst/issues/85), on local branch `feat/mf-cyber-006-firewall-slice1` over `origin/main@7ea0cd778469900bec28973472d5a46ed5654bba`, comprising 13 feature/test checkpoint commits `d937067`..`4d61d7b`, the reviewed two-file API cleanup, and reconciled package documentation) introduces regression coverage across 24 test files in `tests/MathFirst.Core.Tests/CyberDefense/` (11 added, 13 modified):

### 35.1 Added Test Suites (11 Files)

1. **`CyberDefenseFirewallPolicyTests.cs`** (*Slice 1, `d937067`*): Pure domain unit tests for `CyberDefenseFirewallPolicy` covering unlock level 5, max Rank/capacity 3, required player levels (5/20/50) and SP costs (3/8/15) for Ranks 1–3, recharge increments (+2 units on correct attempt, +1 unit on incorrect attempt), recharge threshold (30 units per shield charge), full-capacity pause without overflow banking, and fail-closed boundary validation.
2. **`CyberDefenseBeginnerAssistancePolicyTests.cs`** (*Slice 1, `d937067`*): Pure domain unit tests for `CyberDefenseBeginnerAssistancePolicy` covering qualifying Sector 1 pre-boss defeat evaluation, 3-consecutive-defeat trigger threshold, saturating streak counter, streak reset on reaching Sector 1 Boss or clearing Sector 1, 1-charge temporary Emergency Shield grant (`DEC-01`) when `firewallRank == 0`, assistance clearing upon Sector 1 clear, and assistance ineligibility when permanent `firewallRank >= 1`.
3. **`FirewallRechargeAndAbsorptionTests.cs`** (*Slice 2, `aad7df7`*): Pure domain state machine and run-state tests for `CyberDefenseRunState` (`ShieldCapacity`, `ActiveShields`, `ShieldRechargeUnits` with invariant `0 <= ActiveShields <= ShieldCapacity`), `CyberDefenseCombatTransitionResult` (`IsShieldAbsorbed`, `AbsorbedEnemyDamage`), and `CyberDefenseStateMachine.ApplyAttempt` verifying 1-for-1 shield absorption before player HP loss, dual-outcome shield recharge on non-defeat turns when `ActiveShields < ShieldCapacity`, full-capacity recharge suppression (`ShieldRechargeUnits == 0` when `ActiveShields == ShieldCapacity`), zero-capacity no-recharge invariants (`ShieldCapacity == 0` requires `ActiveShields == 0` and `ShieldRechargeUnits == 0`), and reboot shield restoration on game over.
4. **`SqliteGameplayStoreFirewallPersistenceTests.cs`** (*Slice 3, `3cdb488`*): SQLite persistence round-trip and constraint tests for Firewall progression (`firewall_rank`, `consecutive_early_defeats`, `is_beginner_assistance_active`), run-state (`shield_capacity`, `active_shields`, `shield_recharge_units`), and receipt-ledger (`is_shield_absorbed`, `absorbed_enemy_damage`, `next_shield_capacity`, `next_active_shields`, `next_shield_recharge_units`) columns in `mathfirst_gameplay.db`.
5. **`SqliteGameplayStoreSchemaV5MigrationTests.cs`** (*Slice 3, `3cdb488`*): Schema V4 $\to$ V5 migration tests verifying `firewall_rank`, `consecutive_early_defeats`, and `is_beginner_assistance_active` in `gameplay_progression`; `shield_capacity`, `active_shields`, and `shield_recharge_units` in `gameplay_run_state`; and `is_shield_absorbed`, `absorbed_enemy_damage`, `next_shield_capacity`, `next_active_shields`, and `next_shield_recharge_units` in `gameplay_receipt_ledger`.
6. **`SqliteGameplayStoreFirewallPurchaseTests.cs`** (*Slice 4, `2c8ebe6`*): Transactional purchase tests for `SqliteGameplayStore.PurchaseFirewallUpgradeAsync(int expectedRank, long expectedResetEpoch, CancellationToken)` covering atomic SP deduction (`earned_sp = spent_sp + available_sp`), store-level player level and max-rank validation (throwing `InvalidOperationException`, distinct from the application-layer `UpgradePurchaseStatus.LockedLevel` status mapped by `UpgradeTerminalViewModel`), optimistic `expectedRank` and `expectedResetEpoch` concurrency fencing, and automatic clearing of `is_beginner_assistance_active = 0` upon Rank 1 purchase.
7. **`CyberDefenseQuestionBoundFirewallActivationTests.cs`** (*Slice 5A, `c07d72a`, `446aa31`, `48fc9c6`*): Question-bound permanent Firewall capacity activation tests verifying mid-question purchases do not alter the active question's shield capacity (`DEC-02`), activation occurs on `FactInstanceRevision` advance granting +1 `active_shields` and +1 `shield_capacity` per newly activated rank (clamping `shield_recharge_units = 0` when `active_shields == shield_capacity` or preserving `shield_recharge_units` when still below capacity), deferred activation when unconsumed pending intents exist (`DeferredPendingIntent`), and deterministic `ControlledGatedGameplayStore` (`TaskCompletionSource` barrier) concurrency tests proving in-flight activation is fenced against Full Local Reset (`RejectedResetPending`, `RejectedEpochMismatch`).
8. **`CyberDefenseBeginnerAssistanceRuntimeTests.cs`** (*Slice 5B, `9c2faf6`*): End-to-end transactional runtime tests in `SqliteGameplayStore` and `CyberDefenseSubmissionConsumer` verifying `consecutive_early_defeats` tracking on Sector 1 pre-boss defeats, Boss-reach streak reset, Sector 1 clear deactivation (`is_beginner_assistance_active = 0`, `consecutive_early_defeats = 0`, and Sector 2 run state reset to `shield_capacity = 0`, `active_shields = 0`, `shield_recharge_units = 0` when `activated_firewall_rank == 0`), Rank 1 purchase clearing of `is_beginner_assistance_active = 0`, temporary Emergency Shield grant on qualifying Reboot after the 3rd consecutive Sector 1 pre-boss defeat (`shield_capacity = 1`, `active_shields = 1`, `shield_recharge_units = 0` with permanent `firewall_rank = 0` and `activated_firewall_rank = 0`, preserving `0 <= ActiveShields <= ShieldCapacity`), and decoupled `activated_firewall_rank` activation when Rank 1 is purchased while a temporary Emergency Shield is active.
9. **`SqliteGameplayStoreSchemaV6MigrationTests.cs`** (*Slice 5B, `29f0f7e`*): Schema V5 $\to$ V6 migration tests verifying `activated_firewall_rank` addition, `CHECK` constraints (`activated_firewall_rank >= 0 AND activated_firewall_rank <= firewall_rank`), fail-closed legacy backfill, and corruption rejection.
10. **`ProfileDFirewallSimulationTests.cs`** (*Slice 6B, `7b4c303`*): Deterministic headless simulation tests for Profile D (`ProfileD_Learner`, where `SyntheticUpgradePreference.Defensive` is descriptive metadata with `IsUpgradeStrategyExecutable == false` and the headless simulator does not execute in-run Firewall purchases or question-bound capacity activation) verifying configured initial `ShieldCapacity` / `ActiveShields` for Ranks 0–3, 1-for-1 shield absorption before player HP loss, dual-outcome shield recharge (+2 on correct, +1 on incorrect, threshold 30 restoration, surplus carryover, and full-capacity clamping), matched-seed survivability comparisons using `TotalShieldsAbsorbed` (and alias `ShieldsAbsorbed`) alongside reduced `TotalAppliedPlayerDamage`, and bit-exact deterministic replay.
11. **`ProfileEBeginnerAssistanceSimulationTests.cs`** (*Slice 6B, `7b4c303`, `4d61d7b`*): Deterministic headless simulation tests for Profile E (`ProfileE_Beginner`, where `SyntheticUpgradePreference.UnupgradedBaseline` is descriptive metadata with `IsUpgradeStrategyExecutable == false`) verifying 3-consecutive Sector 1 pre-boss defeat streak triggering of a single temporary Emergency Shield on reboot (`ShieldCapacity = 1`, `ActiveShields = 1` while `PermanentFirewallRank = 0`), streak reset on Sector 1 Boss or Sector 2 defeats, single-hit absorption without shield multiplication across retries, emergency shield removal upon Sector 1 clear into Sector 2 (`ShieldCapacity = 0`, `ActiveShields = 0`), ineligibility when `PermanentFirewallRank >= 1`, and canonical witness seed `0xBE6144E` trajectory verification (`TotalShieldsAbsorbed == 1L` / `ShieldsAbsorbed == 1L`).

### 35.2 Modified Test Suites & Simulator Infrastructure (13 Files)

- **Simulator Harness & Telemetry Contract Extensions (`4` files)**: `Simulator/HeadlessCombatSimulator.cs`, `Simulator/SimulationRunConfig.cs`, `Simulator/SimulationTelemetryAccumulator.cs`, and `SimulationTelemetryContractTests.cs` extended to model configured starting shield state, reboot/sector-clear beginner assistance transitions, and optional shield absorption telemetry (`TotalShieldsAbsorbed` / `ShieldsAbsorbed` on `SimulationRunTelemetry` when `TrackShieldTelemetry` is enabled; the headless simulator does not execute Firewall purchases or question-bound capacity activation).
- **Schema & Store Regression Updates (`6` files)**: `SqliteGameplayStoreSchemaV2MigrationTests.cs`, `SqliteGameplayStoreSchemaV3MigrationTests.cs`, `SqliteGameplayStoreSchemaV4MigrationTests.cs`, `SqliteGameplayStorePendingIntentAndConsumerTests.cs`, `CrashSafeResetAndEpochFencingTests.cs`, and `CyberDefenseQuestionBoundAttackDamageTests.cs` updated for Gameplay Schema V6 and Firewall activation coordination.
- **Upgrade Terminal UI & ViewModel Tests (`3` files)**: `UpgradeTerminalViewModelTests.cs` (including the reviewed `MINOR-01` API cleanup replacing `result.Message` with `result.ErrorMessage`), `UpgradeTerminalComponentContractTests.cs`, and `UpgradeTerminalHomeIntegrationTests.cs` extended for Firewall card projection, level-lock (`UpgradePurchaseStatus.LockedLevel`) and affordability states, purchase commands, and EN/DE/RU localization keys.

### 35.3 Documented Execution Evidence & Scope Boundaries

1. **Targeted Execution Evidence (As of 2026-10-19 Review Checkpoints — Not a Full Package Qualification)**:
   - **Historical Reviewed Slice 6B/7 Checkpoint**: `4d61d7b0cceef5fc7953aa730cb7b09482da68fc` on `feat/mf-cyber-006-firewall-slice1` (final candidate `HEAD` after the API cleanup and documentation commit is determined dynamically from live Git).
   - **Slice 6B Focused Simulation & Telemetry Tests**: `82/82` passed in Debug and `82/82` passed in Release (`SLICE_6B_REVIEW_PASS`).
   - **Consolidated Slice 7 Review**: `0 BLOCKER`, `0 MAJOR` (`SLICE_7_REVIEW_PASS`).
   - **Focused API Cleanup (`MINOR-01`)**: Removal of redundant `UpgradePurchaseResult.Message` alias in `src/MathFirst.Application/Gameplay/UpgradePurchaseResult.cs` and replacement of the single test call site in `tests/MathFirst.Core.Tests/CyberDefense/UpgradeTerminalViewModelTests.cs` with `ErrorMessage` — verified with `63/63` passing tests in `UpgradeTerminalViewModelTests` in Debug and Release (`FIX_APPLIED_TESTS_PASS`), with package documentation corrections verified in `DOCUMENTATION_CORRECTION_PASS`.
2. **Formal Validation & Integration Boundary**:
   - Final candidate `HEAD` on `feat/mf-cyber-006-firewall-slice1` incorporates the 13 prior feature/test checkpoints (`d937067`..`4d61d7b0cceef5fc7953aa730cb7b09482da68fc`), the reviewed two-file API cleanup, and reconciled package documentation; live Git (`git rev-parse HEAD`) and [Issue #85](https://github.com/Tachiguro/MathFirst/issues/85) are authoritative for current commit and lifecycle state.
   - Formal exact-candidate `FULL_VALIDATION` has not yet been recorded for `MF-CYBER-006` as of this documentation reconciliation.
   - The branch has not been pushed, no Pull Request has been opened or merged, and no release or deployment has been performed.
3. **Open Test-Quality & Runtime Validation Limitations**:
   - Prior non-blocking review observations (`MINOR-02`: `UpgradeTerminalComponentContractTests` inspects static Razor source/markup strings rather than rendered DOM/bUnit trees; `NIT-01`: reactive snapshot delivery-order tests in `tests/MathFirst.Core.Tests/CyberDefense/UpgradeTerminalViewModelTests.cs` invoke `RefreshAsync` after `Task.Delay`) remain open and must **not** be represented as resolved.
   - Automated tests do **not** constitute runtime Blazor WebView rendering, keyboard focus-trapping, screenreader, emulator, or physical-device accessibility validation.

---

## 36. Issue #112 Cyber Defense UI Repairs & Synthetic Persona Characterization (PR #113)

[Issue #112](https://github.com/Tachiguro/MathFirst/issues/112) / [PR #113](https://github.com/Tachiguro/MathFirst/pull/113) repairs presentation defects observed on Android. Its regression evidence lives in `tests/MathFirst.Core.Tests/CyberDefense/`:

1. **`Issue112UiRepairsRegressionTests.cs`**:
   - **Three-layer spotlight stacking**: `.tutorial-backdrop` (z-index 90, `background: rgba(0, 0, 0, 0.75)`, `backdrop-filter: blur(3px)`) sits below the active spotlight target (z-index 96) and above normal background content (z-index 0), dimming the background without obscuring the spotlighted element. `.tutorial-overlay` (z-index 100) has a transparent background and `pointer-events: none` to allow uninhibited visual presentation of the target while blocking clicks via the backdrop, and `.tutorial-card` sits at z-index 101 (`pointer-events: auto`) above the highlighted target.
   - **Content-safe scroll layout**: `.tutorial-card` enforces `max-height` with `overflow: hidden`; `.tutorial-card-header` and `.tutorial-card-actions` are pinned with `flex-shrink: 0`; and `.tutorial-card-body` provides `flex: 1 1 auto`, `min-height: 0`, and `overflow-y: auto`. The expression-keypad card uses a responsive ceiling (`min(280px, 46vh)`) with compact landscape overrides (`@media (max-height: 480px)`), preventing clipping and overflow traps.
   - **Rendered component markup**: `TutorialComponent_RenderedMarkup_RendersBackdropAndAccessibleModalDialogAcrossAllSteps` validates through `HtmlRenderer` that `.tutorial-backdrop` (`aria-hidden="true"`) and `.tutorial-overlay` (`role="dialog"`, `aria-modal="true"`) render as siblings across steps 0–3 in EN, DE, and RU.
   - **Firewall eligibility copy**: `UpgradeTerminal_FirewallLockedNotice` is a `{0}` template in EN/DE/RU with no hardcoded level; the rendered Upgrade Terminal (real `SqliteGameplayStore`, synthetic player levels 1/4/5/6) shows the notice and `locked-card` only while `CyberDefenseFirewallPolicy.IsRankUnlockedAtLevel(1, level)` is false, with the policy `UnlockLevel` (5) as displayed requirement, and enables purchase exactly when `CanPurchaseNextRank` allows it. Max-rank cards never render as locked.
   - **Early boss scale**: `CyberDefenseHudViewModel.FromRunState` (the production projection) yields `opponent-scale-boss` for Sector 1–2 bosses and `opponent-scale-sector-boss` for Sector 3+ bosses, and the rendered `CyberDefenseHud` artwork wrapper carries that class. Ordinary opponents keep the sector-agnostic progressive classes and authoritative HP across Sectors 1–12. Scale is presentation-only.
2. **`SpotlightTutorialLifecycleTests.cs` (Issue #112 section)**: Through the rendered `Home` fixture, tutorial replay during `ManualPause` opens over an inert pause gate with Skip/Back/Next/Finish present at the relevant steps, keeps timing suspended through dismissal until Resume, and preserves accrued time and fact revision. The Upgrade Terminal renders once, outside `<main class="training-card">`, with header/top region/practice layout inert, keypad and keyboard input ignored, timing suspended, and identical expression markup after close; opening it from the pause overlay returns to a responsive (non-inert) pause gate without resuming timing.
3. **`Issue112SyntheticPersonaSimulationTests.cs`**: Three seeded personas drive a real `TrainingSession` in fresh `CurriculumManaged` mode with a fake clock, isolated temporary learner/gameplay SQLite stores and synthetic intent timestamps. Every presented fact is checked against `CurriculumUnlockPolicy.GetUnlockedOperations`; stage transitions must be strictly increasing, never occur on an attempt that leaves broad weakness active, and precede the first appearance of the unlocked operation. A repeat-run test asserts identical fact traces. Measured, pinned outcomes:

| Persona | Seed | Attempts | Answer rule | Observed correct | Stage transitions (attempt) | Final HP / Level |
|---|---|---|---|---|---|---|
| A Beginner | 42 | 50 | 55% probability, 4.5–8 s | 32 (64.0%) | none (Addition only) | 32 / 3 |
| B Intermediate | 1337 | 75 | 85% probability, 1.8–3.5 s, `add:1+1` always wrong | 33 (44.0%) | none (Addition only) | 18 / 3 (1 game over) |
| C Fluent | 20261030 | 80 | 98% probability, 0.7–1.4 s | 79 (98.8%) | none (Addition only) | 100 / 6 |

   These are characterizations, not a balance or pacing assessment, and they are distinct from the P3 personas in §26.
   - **Current pins (Issue #114)**: re-measured under the ADR-0013 D10 proficiency gate (§38). No persona earns Subtraction within its 50–80 attempts, since that requires all 121 Addition facts through `10 + 10`. Persona B now asserts that the always-missed `add:1+1` keeps the learner in Addition while it continues to be revisited.
   - **Historical pins**: under the superseded ADR-0012 tolerant introduction gate, the personas reached S2/S3/S4 at 4/9/39 (A), 7/17/30 (B) and 4/9/19 (C). Production `TrainingSession` still stamps `LastPracticedAt`/`UpdatedAt` from the wall clock; the simulations do not depend on those values.

**Evidence boundaries**: Narrow-header geometry and tutorial spotlight layering and scrolling were measured in a local Chromium headless harness across narrow and standard mobile viewports (320x568, 360x640, 412x915) and landscape viewports (640x360, 800x400) in EN, DE, and RU with 1.0x, 1.25x, and 1.35x text scaling. Bounding rectangles, stacking order, element hit testing (`document.elementFromPoint`), and internal scrollability were empirically verified. However, automated Chromium measurements and C# `HtmlRenderer` tests do **not** constitute Android WebView, Android OS font-scaling, or physical device verification. Exact-candidate `FULL_VALIDATION` evidence is recorded on PR #113.

---

## 37. Issue #117 Upgrade Terminal Scroll/Focus Trap — Rendered Chromium Regression

[Issue #117](https://github.com/Tachiguro/MathFirst/issues/117) fixes an Upgrade Terminal that opened scrolled to the bottom and could not be scrolled back. Root cause: the shared `.practice-overlay-content` is `display: grid`, so the terminal's clipped (`overflow: hidden`, bounded `max-height`) content never let `.upgrade-cards-container` become the scroll container, and the initial `FocusAsync()` scrolled the clipped content to the focused button. The correction is scoped to `UpgradeTerminal.razor(.css)`: a local bounded flex column, a minimum cards viewport, a content-scroll fallback for enlarged text, a compact `@media (max-height: 520px)` layout, wrapping Level/SP pills and `FocusAsync(preventScroll: true)` with the unchanged focus-target policy. The global dialog contract in `app.css` is unchanged.

`tests/MathFirst.Core.Tests/CyberDefense/Issue117UpgradeTerminalRenderedLayoutTests.cs` with `ChromiumLayoutHarness.cs` is an automated rendered regression, not a static CSS check:

1. **Production inputs**: markup from the real `UpgradeTerminal` and `Home` components (`HtmlRenderer`, synthetic temporary `SqliteGameplayStore`, synthetic player levels 1/6/80, fake clock); production `bootstrap.min.css`, `app.css` and the `CyberDefenseHud`/`UpgradeTerminal` scoped stylesheets in `index.html` order. Razor CSS isolation is emulated by appending a scope attribute to each selector's last compound and stamping it on the component subtree.
2. **Initial focus**: the real component lifecycle runs in a minimal test `Renderer` with a recording `IJSRuntime`; the captured `Blazor._internal.domWrapper.focus` element and `preventScroll` flag are replayed in Chromium.
3. **Chromium execution**: one headless Chromium process per test (`--dump-dom`, temporary profile, no network), each scenario in a same-origin iframe sized to the CSS viewport. Browser discovery: `MATHFIRST_CHROMIUM_PATH`, then standard Chrome/Edge locations; a missing browser fails the test as `ENVIRONMENT_BLOCKED` rather than passing.
4. **Matrix**: 384x744, 320x640 and 744x384 viewports; EN/DE/RU; none/some/all-unlocked affordability; light and dark; 130% root font size; reduced motion forced on and off. Home scenarios open from the active HUD and from Pause.
5. **Measured assertions**: exact viewport size; no element scrolled by the opening focus; title, subtitle, Level and SP fully visible at open and after scrolling the cards; Close pinned, unmoved and the `elementFromPoint` hit target; cards user-scrollable (`overflow-y` auto/scroll) with a viewport of at least 96 px; first card header visible at start and last card cost row reachable; each purchase control reachable as a hit target; no horizontal overflow; scrolling confined to the cards container. Enlarged text may fall back to scrolling the whole terminal content (user-scrollable, Close reachable, header visible at open); ordinary text must stay pinned. Home: expression row, answer input, keypad, top region and pause gate keep their rectangles while open and after close, background controls are inert and covered by the modal, keypad/keyboard input is ignored, active time stays frozen while open, and the gate state, fact revision and answer buffer are restored.

**RED/GREEN**: all five focused tests (four rendered plus `UpgradeTerminal_InitialFocus_HandlesAffordabilitySensibly`) fail against base `61d1e6d` (at 384x744 with no affordable upgrade the content is a grid with `scrollTop` 790 and the title 0% visible) and pass after the correction.

**Evidence boundaries**: Chromium on Windows is not Android System WebView; 130% root font size approximates but is not Android font scaling; the Razor isolation emulation is not the build-time rewriter. With `preventScroll`, a focused purchase button may begin outside the visible cards viewport in short landscape or enlarged-text layouts. Physical Android acceptance of Issue #117 requires a separate owner-authorized device retest.

---

## 38. Issue #114 D10 Proficiency-Gated Operation Unlock (ADR-0013)

[Issue #114](https://github.com/Tachiguro/MathFirst/issues/114) replaces the ADR-0012 introductory D01 unlock with D10 prerequisite mastery ([ADR-0013](decisions/ADR-0013-d10-proficiency-gated-operation-unlock.md)). Evidence lives in `tests/MathFirst.Core.Tests/`:

1. **`Issue114UnlockRegressionTests.cs`**: focused RED/GREEN regressions over the long-standing `EvaluateNextStage` and `TrainingSession` surfaces. They cover the following cases:
   - introductory D01 evidence alone;
   - `10 + 10` unresolved after the Addition band passed D10;
   - a repeatedly incorrect `4 + 1`, and recovery only through a later correct retrieval;
   - all Addition facts mastered while the band is still D10;
   - unattempted `10 − 10`;
   - missed `10 × 10`;
   - complete D10 mastery unlocking exactly the next stage, blocked by broad weakness;
   - a fresh fluent learner staying Addition-only for 100 attempts.

   **RED**: 8 of 11 fail against the ADR-0012 policy at `2b52563`. The 3 positive complete-mastery cases also pass there. **GREEN** after the change.
2. **`CurriculumUnlockPolicyTests.cs`**: stage mapping, monotonicity, no stage skipping and the broad-weakness contracts are kept. Stage-transition contracts are rewritten for D10 mastery. New contracts cover:
   - mastery-set sizes and ownership (121/66/121; Division none);
   - boundary facts;
   - fact evidence (unattempted, exposed-only, latest incorrect or in remediation are never mastered; latency is ignored);
   - `PrerequisiteMasteryEvidence` reporting;
   - fail-closed missing progressions;
   - no substitution by bands above D10;
   - unchanged legacy migration predicates.
3. **`Issue114ProficiencyUnlockPersonaTests.cs`**: deterministic synthetic personas drive a real `CurriculumManaged` `TrainingSession` against isolated temporary SQLite stores with a fake clock. Answers are scripted per durable fact encounter, with no random seeds.
   - Each committed attempt evaluates `EvaluatePrerequisiteMastery` against durable store rows (`LoadItemStatesAsync`, implemented by `SqliteLearnerStore`; see item 4 for adapters without it).
   - Every stage transition must occur on the first attempt whose durable state satisfies the predicate without broad weakness, with all D01..D10 prerequisite facts actually attempted.
   - Presented operations must always belong to the current stage.

   Pinned measurements (attempt positions):

| Persona | Script | Stage 2 | Stage 3 | Stage 4 | Notes |
|---|---|---|---|---|---|
| Fast fluent adult | all correct, 800 ms | 121 | 254 | 618 | Addition only until 121 = minimum possible |
| Slow but correct | all correct, 9,000 ms | 121 | 254 | 618 | identical fact sequence to 800 ms |
| Beginner never solves `4 + 1` | `4 + 1` always wrong, 7,000 ms | — | — | — | 400 attempts: 212 correct / 188 incorrect, Addition only, stays `ADD-D04`, ≥ 5 other accessible facts keep being practiced |
| Beginner recovers `4 + 1` | wrong on first 6 encounters | 134 | — | — | unlock after the last miss |
| Weak fact inside D10 | `10 + 7` wrong on first 20 encounters | 160 | — | — | Addition passes D10 (90% rule) before the unlock |
| Boundary miss `add:10+10` / `sub:10-9` / `sub:10-10` / `mul:10*10` | first 2 encounters wrong | 124 / 121 / 121 / 121 | 256 / 258 / 260 / 254 | 618 / 620 / 623 / 623 | dependent unlock later than the error-free reference |
| Restart every 100 attempts | each `7 − x` wrong once | 121 | 272 | 632 | 7 restart segments |
| Mixed learner | first encounter wrong when `(a + b) mod 7 = 0` | 148 | 312 | 723 | New, Due, Remediation all present; every unlocked operation appears in each 30-attempt window |

   Further persona coverage:
   - Existing learners seeded at Stage 2/3/4 keep their stage and every unlocked operation without D10 evidence, even with every third answer wrong.
   - Subtraction, Multiplication and Division each start at their own `BandIndex 0`, with the first fact owned by their D01. Earlier operations stay scheduled after Division unlocks.
   - Custom Practice with all four operations remains independent of `CurriculumStage`.
   - Repeated runs are bitwise deterministic.
4. **`Issue114MasteryReadContractTests.cs`**: store-capability contract for the durable mastery read ([ADR-0013 §4](decisions/ADR-0013-d10-proficiency-gated-operation-unlock.md)). There is no `LoadSnapshotAsync` fallback for `ILearnerStore.LoadItemStatesAsync`. A delegating adapter over a synthetic temporary SQLite database controls only the mastery read and the runtime-snapshot shape; commits stay genuine. Durable D10 Addition evidence is seeded through `D10MasteryTestSeed`.

   | Test | Contract |
   |---|---|
   | M01 | Unsupported query with a sparse runtime snapshot never unlocks Subtraction across 12 correct restarted attempts. The same database then unlocks on the next accepted submission once an adapter implements the query, and the stage persists. |
   | M02 | Unsupported query with a complete runtime snapshot (the default `LoadRuntimeSnapshotAsync`) unlocks from the snapshot item states. |
   | M03 | A transient read failure (1 and 3 consecutive failures) withholds the unlock while practice and commits succeed. The read is retried on each commit, and the first accepted submission after the first successful read unlocks. |
   | M04 | Unsupported is learned once per `(generation, stage)` and not retried on every commit. |
   | M05 | With one D10 fact missed or unattempted, no store capability (supported, unsupported with a complete snapshot, supported after two transient failures) unlocks, over 12 attempts. |
   | M06 | An earned Stage 2 survives wrong answers on an unsupported and on a persistently failing adapter, in memory and after reopening. |

   Mutation check: making the failure path cache its key as loaded fails the M03 recovery assertions (2 of 9); the change was reverted.
5. **Adapted existing suites**: tests that pinned the superseded rule (`TrainingSessionUnlockIntegrationTests`, `P3SchedulerTransitionRegressionTests`, `P3MonotonicityRegressionTests`, `P3LegacyDormantEvidenceRegressionTests`, `P3PersonaSimulationRegressionTests`) now seed genuine durable D10 evidence through `D10MasteryTestSeed`. Their unlock, atomic-commit, durability, ordinal, monotonicity and dormant-evidence assertions are otherwise unchanged. PersonaB of the P3 suite and Issue #112 PersonaB now assert that a persistently missed foundation fact blocks the unlock while practice continues. Two `ProgressionCoherenceAuditTests` profiles that audit all-four band mechanics run in `Custom` all-four mode. The Issue #112 persona pins are re-measured (§36).

**Evidence boundaries**: synthetic scripted personas, not studies of real learners and not balance calibration. No real learner database was opened. Only Core automated tests and native builds were run; physical Android gameplay, device performance of the extra item-state query, and UI unlock notification ([Issue #116](https://github.com/Tachiguro/MathFirst/issues/116)) are not verified.

---

## 39. Issue #121 Manual Continue After Boss Recap and System Restart

[Issue #121](https://github.com/Tachiguro/MathFirst/issues/121) replaces the automatic dismissal of the sector-boss recap and the System Restart screen with an explicit, user-confirmed Continue. This is a presentation-barrier change only: combat damage, XP, Skill Points, purchased upgrades and ranks, curriculum, FSRS, persistence schema and the Level 1 / Sector 1 restart are unchanged. Evidence lives in `tests/MathFirst.Core.Tests/CyberDefense/`; every test uses synthetic receipts, fake delays/clocks and temporary isolated stores, never real learner data.

1. **`CyberDefensePresentationSequenceTests.cs`** (fake delay clock; every delay is released by the test, never by wall time):
   - Victory (2 s) → authoritative recap → Continue revealed only after the 3 s reveal delay; an early tap is rejected and leaves no latched click. *(Superseded for the boss by Issue #138, section 46: one result card with Continue from the start. The 3 s reveal and early-tap rejection still apply to System Restart.)*
   - The recap and the System Restart stay for 30 simulated seconds of revalidation ticks (2 s each) and are never released by a timer.
   - One `Acknowledge` releases the barrier exactly once (64 parallel taps accept one); `RunAsync` returns `true` only for the acknowledged, still-valid presentation.
   - Stale, zero, negative and earlier-ceremony ids are rejected; one acknowledgement cannot affect a later ceremony.
   - `Cancel`, cancellation tokens, a new reset epoch, an invalidated context before or during the wait and an invalidation observed after the tap all release the barrier fail-closed without acknowledgement and leave no pending Continue.
   - Missing or mismatching recap data stays presentable and still requires Continue; duplicate recovered receipts are presented once; normal defeats and Calm Mode suppressed receipts start no presentation; a failing delay surfaces to the caller and releases the barrier.
2. **`CyberDefenseHomePresentationTests.cs`** (real `Home` component, in-memory learner, temporary `SqliteGameplayStore`):
   - A boss recap held for 30 simulated seconds keeps the question frozen (elapsed time and `FactInstanceRevision` unchanged, practice surface inert); eight concurrent Continue taps plus stale ids advance the question exactly once with no new receipt, XP, run-state change, learner commit or attempt.
   - Global Enter and stale/zero Continue ids cannot bypass the modal before or after the reveal.
   - Background, disposal, reset and Cyber Defense mode change during the wait release fail-closed: no advance of the old generation, no leaked time after returning to the foreground, no pending Continue.
   - The System Restart needs a manual Continue, leaves the purchased Attack, Critical Strike and Overdrive ranks and spent Skill Points unchanged, keeps the Sector 1 run state and the incorrect-answer feedback until acknowledged. (A purchased Firewall shield would absorb the final hit, so this fixture buys no Firewall.)
   - The earlier recovery, cold-start, retry, disposal and background tests were adapted to reveal and press Continue.
   - **Acknowledgement authority (Gate C review finding)**: `Home` advances a committed correct boss/System Restart answer only when `RunAsync` returned `true` for the current submission. A clock failure after the reveal, a transient SQLite read failure during revalidation or after the tap, an unreadable receipt on re-entry, mode invalidation, background cancellation, disposal and learner reset all hold the question on CorrectFeedback: `FactInstanceRevision`, the input render version, the last prepared revision, timing, XP, run state, attempts and learner commits are asserted unchanged. The persistence-retry path no longer renews the input while held.
   - **Recovery**: a held answer shows an explicit localized Continue dialog and is also resumed on foreground return, mode toggle, re-entry and Enter. Recovery presents the recap again under a new identity (a stale id cannot release it), creates no receipt, XP or answer, and only its own Continue advances the question once. Repeated triggers start a single replay. Incorrect-answer System Restart keeps its own feedback Continue and is never auto-advanced.
3. **`CyberDefenseCeremonyRenderingTests.cs`**: EN/DE/RU localized recap (accuracy, mistakes, active time, XP, level-ups), restart and Continue copy; Continue absent until revealed and exactly one `type="button"` when revealed on recap, unavailable-recap and restart; modal dialog semantics (`role="dialog"`, `aria-modal`, `aria-labelledby` the heading, polite actions region); inconsistent counts render the unavailable message instead of totals; mistake counts derived from real answer counts (`null` when impossible); the component raises its callback once per presentation identity.
4. **`Issue121CeremonyRenderedLayoutTests.cs`** with `ChromiumLayoutHarness.cs` (`ceremony` probe): production `CyberDefenseCeremony` markup and scoped CSS in headless Chromium at 320x640, 384x744, 320x480 and 744x384, EN/DE/RU, recap with very large synthetic numbers, unavailable recap, restart and victory, light/dark, 130% root font size, reduced motion forced on and off. Measured: heading fully visible at the top, scrollable overlay, no horizontal overflow, Continue at least 44 px tall and wide, fully visible after scrolling, the `elementFromPoint` hit target, inside the card, no Continue during the victory animation, and the victory animation disabled under reduced motion. Mutation check: shrinking and displacing the button fails 630 scenarios; the change was reverted. A missing browser fails as `ENVIRONMENT_BLOCKED` rather than passing.

**RED/GREEN**: against behavior-less API stubs (the old automatic timers), 40 of the 59 focused sequence, Home and rendering tests failed on behavior (not on compilation); all pass after the implementation, together with the layout test. Review-finding remediation: against the unfixed `Home`, 14 of the 34 Home presentation tests failed on behavior (the question reached `AwaitingAnswer` without a Continue); all pass after the fix.

**Evidence boundaries**: fake delays prove the sequencing contract, not wall-clock duration on a device; Chromium on Windows is not Android System WebView; 130% root font size approximates but is not Android font scaling; screen-reader announcements are verified as markup semantics, not with TalkBack. Physical Android acceptance of Issue #121 requires a separate owner-authorized device retest.

---

## 40. Issue #122 Simplified Gameplay HUD, Player Level/XP and Arithmetic Stage Strip

[Issue #122](https://github.com/Tachiguro/MathFirst/issues/122) simplifies the active Cyber Defense interface and makes three different progressions visible without mixing them up: **Sector** (current combat run), **Player Level / XP** (permanent) and **arithmetic Stage** (independent per operation). It is a projection and UI change only: arithmetic selection, the D10 mastery gate, curriculum persistence, scheduling, FSRS, XP/Level/Skill Point awards, combat damage, purchase rules and the persistence schema are unchanged. Evidence lives in these synthetic suites (temporary SQLite stores, fake or inert clocks, no real learner data):

1. **`Issue122OperationStageProjectionTests.cs`** (pure `OperationStageHudProjection`): Addition-only curriculum; newly unlocked Subtraction appears even when the preference only enables Addition; every operation shows its own stage (`+ 11`, `− 1`, `× 1`, `÷ 1` style values, not the Addition stage); exactly the unlocked operations in canonical order for Stage 1–4; locked operations stay hidden even with advanced stored bands; earned stages stay monotonic on unlock; an unlocked operation without a stored stage is shown as unavailable; Custom Practice keeps the normalized preference semantics; the projection mutates nothing.
2. **`Issue122PlayerProgressHudTests.cs`**: HUD rendering of `PlayerLevelProgress` at Level 1 with 0 XP, one XP below a threshold, exactly on a threshold and after a multi-level award; EN/DE/RU labels with `role="progressbar"`, `aria-valuenow/min/max` and localized `aria-valuetext`; `Lv. —` placeholder without fabricated values; Sector and Level labels distinct, no Stage text in the HUD; no button in the sector HUD. View-model tests: `HasAuthoritativeStatus` only after a first consistent committed read (a failed first read never produces one), staged-but-uncommitted intents do not change XP, a parked stale refresh cannot replace newer committed progress, GameOver resets only the Sector while level, XP, purchased Attack rank and Skill Points stay, and a purchase never changes level or XP.
3. **`Issue122HomeHudTests.cs`** (real `Home`, in-memory learner, temporary `SqliteGameplayStore`): the header has no mode toggle in EN/DE/RU but keeps Upgrade, Pause and the Settings link; Settings still owns both mode buttons; no header interaction writes the mode preference; the primary Upgrade button exposes the available Skill Points (badge and localized label) and is the only Upgrade entry; Upgrade/Pause/tutorial guards (a tutorial in progress makes Upgrade inert and Pause unavailable; open/close restores the question, timing and Pause menu); the HUD shows the persisted Level/XP at startup, follows the committed receipt after every correct answer and multi-level-up, survives pause, upgrade purchase and resume, re-localizes in place, and refreshes after a background/foreground transition; the Stage strip for Addition-only, Addition + Subtraction (independent stages), Multiplication/Division unlocks, Custom Practice and while another operation is practiced (EN/DE/RU).
4. **`Issue122RenderedLayoutTests.cs`** with `ChromiumLayoutHarness.cs` (`hud` probe): the real Home markup and production CSS in headless Chromium at 320x640, 384x744, 320x480 and 744x384, EN/DE/RU, a starter state, a Firewall-shield state and a wide state (three-digit level, large XP remainder, four operations), light/dark, 130% root font size, reduced motion forced on and off. Each scenario is compared with the same page minus the XP row. Asserted: no horizontal overflow, no overlap among HP/XP bars, labels, header actions and radar, no clipped or covered Upgrade/Pause/Settings controls (28 px minimum for Upgrade and Pause, the 24 px WCAG 2.5.8 floor for the Settings icon), every Stage entry inside the page width, and unchanged question, answer field, keypad keys, header actions and Stage strip geometry (0.5 px at the default text size; at 130% text with a purchased Firewall the XP row may add at most 12 px because the radar graphic is a fixed 46 px).
5. **Updated contracts**: tests that pinned the removed header toggle, the sector `Upgrade ↑` badge, the `AvailableSkillPoints`/`OnOpenUpgradeTerminal` parameters and the preference-filtered strip now assert the new contract (`CyberDefenseUiContractTests`, `Issue112UiRepairsRegressionTests`, `UpgradeTerminalHomeIntegrationTests`, `CyberDefenseHud*Tests`, `ResponsiveAndCorrectAnswerFlowTests`).

**RED/GREEN**: against compile-only stubs (an unrendered HUD parameter, an always-false authority flag and a preference-only projection), 39 of 53 focused logic, HUD and Home tests failed on behavior; all pass after the implementation, together with the Chromium layout test and the existing Issue #117 and #121 Chromium tests. A first layout run showed the unmodified XP row pushing the keypad down by about 13 px; the row was then fitted into the radar-bound panel height.

**Evidence boundaries**: Chromium on Windows is not Android System WebView; 130% root font size approximates but is not Android font scaling; screen-reader behavior is verified as markup semantics, not with TalkBack; hit targets are measured geometry, not touch input. The owner's "Level 1 after death" observation matches the Sector reset; no contradicting device evidence was available. Physical Android acceptance requires a separate owner-authorized device retest.

---

## 41. Issue #125 Cyber Main Menu, Pause and Progressive Upgrade Discovery

[Issue #125](https://github.com/Tachiguro/MathFirst/issues/125) replaces the gameplay Pause and Settings header controls with one Menu button. The ManualPause gate overlay is the cyber main menu: opening it is the authoritative `TrainingSession.PausePractice()`, and only its explicit Continue (`StartOrResumePractice`) resumes. It is a presentation and navigation change plus one read-only projection (`UpgradeDiscoveryPolicy`): XP, HP, combat, Skill Point economy, purchase rules, curriculum, FSRS, arithmetic selection and the persistence schema are unchanged. Evidence uses synthetic in-memory learners, temporary SQLite gameplay stores and fake clocks; no real learner data.

1. **`Issue125GameMenuTests.cs`** (real `Home`, `StepClock`, real `AppBackNavigationCoordinator`):
   - **Header**: exactly one `pause-practice-btn` Menu control with localized label and accessible name (EN/DE/RU, label contained in the name), `aria-haspopup="dialog"`; no Settings link, no pause icon; offered only during answer entry.
   - **Pause authority**: opening is synchronous, enters ManualPause, freezes active time over 60 simulated seconds, keeps the question, renders exactly one dialog with no keypad or answer field. Continue, a repeated Continue and Enter produce one Running transition with unchanged gate activation revision, question, active time and commits.
   - **Navigation**: leaving for Settings (Home disposed, `PauseItemTiming`) and returning keeps ManualPause and frozen time, also after background/foreground; only Continue resumes. A learner reset made while Home is unmounted shows the new generation's menu (empty summary) and Continue resumes only the new question.
   - **Menu content**: localized kicker, Continue, Settings (`href="settings"`, the only link), Progress toggle (`aria-expanded`/`aria-controls`) and Tutorial; no disabled or placeholder controls. The Progress region shows the real `GetSessionSummary()` values, the `OperationStageHudProjection` stages and the committed Level/XP, and toggling changes no session, store or learner state. Calm Mode shows no Level, Tutorial or Upgrade.
   - **Tutorial & help**: reuses the replay request and in-place presentation over the inert, still-paused menu; a second request is ignored; finish and skip leave ManualPause with frozen time and focus on Continue, which then resumes once.
   - **Input isolation**: keypad, typed input and direct `Submit` reach no paused question; Enter resumes once and never submits.
   - **Android Back**: passes through on the ready gate; opens the menu during answer entry; is safely consumed while an authoritative blocking gameplay surface owns the screen (the open menu, tutorial, Upgrade Terminal, boss recap, System Restart, feedback, teaching intervention, session check-in, persistence recovery) and never resumes, advances or escapes to native fallback; the handler is unregistered on disposal.
   - **No stacking**: the menu cannot open over the onboarding tutorial, the Upgrade Terminal, a submission in flight or the background-resume gate; the terminal opened from the menu is the single top layer and closes back to the paused menu.
   - **Upgrade discovery**: a fresh learner sees no Upgrade text or control anywhere; the first level-up (1 earned SP) reveals header and menu entries that lead to a genuinely purchasable Attack rank; spending every Skill Point keeps discovery across reopen, Settings navigation and a cold restart over the same synthetic database; an unreadable first snapshot fails closed while a later failed read keeps discovery; a full gameplay reset hides it again; the policy derives only from earned Skill Points and the cheapest real upgrade cost.
   - **Ledger**: repeated menu, progress, terminal, Back and Settings interactions write no XP, Skill Points, ranks, run state, attempts, commits or mode preference.
   - **Contracts**: exact EN/DE/RU copy; `.game-menu-action` 44 px minimum height, dark-theme panel rule and a reduced-motion rule.
2. **`CyberDefenseHomePresentationTests.cs`** (Issue #121 fixture): while a boss recap is blocking, the menu cannot open, Back is safely consumed and the header is inert; after the recap's own Continue the menu pauses normally. After System Restart and its manual Continue, purchased Upgrade access stays discovered in the header and the menu.
3. **`Issue125GameMenuRenderedLayoutTests.cs`** with `ChromiumLayoutHarness.cs` (`menu` probe): the real menu markup and production CSS at 320x480, 320x640, 384x744 and 744x384; EN/DE/RU; fresh, discovered, expanded (four operations, three-digit level) and Calm variants; light, dark and 130% root font size; reduced motion forced on and off. Measured: expected action count, no keypad or header Menu under the open menu, no horizontal overflow, heading fully visible when opened, panel inside the page width, every action at least 44x44 px, fully visible, unclipped, uncovered (`elementFromPoint`) and without text overflow after being scrolled into view, scrolling confined to user-scrollable containers, expanded progress content reachable, entrance animation present by default and `none` under reduced motion.
4. **Updated contracts**: the Issue #122 Chromium HUD test now measures the Menu control at 44 px and asserts that the Level 1 starter learner sees no Upgrade button; header and static contract tests that pinned the removed Pause icon, `Training_Pause` header copy and Settings link assert the new Menu contract (`Issue122HomeHudTests`, `ResponsiveAndCorrectAnswerFlowTests`, `AdaptiveLearningUxCompletionTests`). Home fixtures register an `AppBackNavigationCoordinator`.

**RED/GREEN**: against behavior-less stubs (an always-true discovery policy and view-model flag, i.e. the pre-#125 always-visible Upgrade, empty menu/progress/tutorial handlers, no Back registration, no new copy or styles), 33 of the 36 focused tests (`Issue125GameMenuTests`, the two new Issue #121 presentation tests and both `Issue125GameMenuRenderedLayoutTests` cases) failed on assertions, none on compilation or fixture errors. The three that passed are guards that must hold before and after (no menu over the onboarding tutorial, terminal, a submission or the background gate; Back ignored over the terminal and feedback; no ledger writes). All 36 pass after the implementation. The first rendered run found two real defects, both fixed in `app.css`: at 130% text without an Upgrade button the Menu control was squeezed and clipped in the header, and hiding the 44 px Menu while the Upgrade Terminal is open shrank the header and moved the question and keypad by 3–9 px. The header actions now keep their size (`flex-shrink: 0`, `min-height: 2.75rem`), and the Issue #117, #121 and #122 Chromium tests pass again.

**Evidence boundaries**: Chromium on Windows is not Android System WebView; 130% root font size approximates but is not Android font scaling; screen-reader behavior is verified as markup semantics, not with TalkBack; Back is exercised through `AppBackNavigationCoordinator`, not the Android `OnBackPressed` dispatch; hit targets are measured geometry, not touch input. Physical Android acceptance requires a separate owner-authorized device retest.

---

## 42. Issue #123 Upgrade Spotlight and Operation Unlock Announcements

[Issue #123](https://github.com/Tachiguro/MathFirst/issues/123) adds two one-time presentations after a newly committed answer: the Upgrade spotlight when that commit first earns a genuine purchasing opportunity, and a Subtraction, Multiplication or Division announcement when that commit advances `CurriculumStage`. It is a presentation change only: XP, Skill Points, purchase rules, combat, curriculum and D10 unlock rules, FSRS, arithmetic selection and the persistence schema are unchanged, and no presentation state is persisted.

**Lifecycle contract**: `Submit` (and persistence-failure recovery) compares the pre-commit `CurriculumStage` and an authoritative pre-commit "Upgrade not yet discovered" snapshot with the committed result; only a transition observed across that very commit can present anything. After an unchanged Issue #121 recap/System Restart (still awaited until its own Continue), the presentations open as a gate over the committed answer, which stays on CorrectFeedback with timing paused and the practice surface inert. The submission task then completes: it never awaits the user. Only the gate's own explicit actions advance the question, exactly once, through the same fenced advance as an acknowledged recap (learner generation, submission identity, CorrectFeedback): the unlock's Continue; the spotlight's Later, Escape or Android Back; or opening the real terminal from the spotlight or the spotlighted header control, after which the terminal's Close releases the gate. Presentations unacknowledged behind a cancelled recap follow its recovery. Leaving Home drops an open gate without acknowledging it, and re-entry advances the committed answer without repeating it (at-most-once, in memory).

1. **`Issue123PresentationGateTests.cs`** (shared Issue #125 `MenuFixture`, real `Home`, `StepClock`; every test time-bounded):
   - **Former hang**: the Level 2 / first Skill Point submission completes within the bound; the spotlight is the single dialog over an inert main, the header stays interactive and the real Upgrade button carries the spotlight target without `disabled`; one attempt, one commit, latency fixed at submission.
   - **Gate isolation**: keypad, typed input, direct `Submit`, Enter, held-answer recovery, feedback advance, menu and resume reach nothing over 60 simulated seconds; Later then advances once with a fresh question whose active time starts at zero. Repeated or foreign acknowledgements advance once and write no further commit, XP or Skill Points.
   - **Real terminal**: the spotlighted header handler and the spotlight action open the real terminal with localized EN/DE/RU guidance; the question stays held until Close; nothing is auto-bought, and a purchase is made only through the terminal.
   - **Never from persisted state**: no spotlight for an already discovered Upgrade, without a new opportunity or in Calm mode; none on rerender, re-entry or later answers; no announcement for an already persisted Stage 2 or 4.
   - **Unlocks**: a synthetic D10 Addition mastery commit shows "Subtraction unlocked" (EN/DE/RU) with dialog semantics over an inert header and main; Back, Enter, the Upgrade handler and the menu do not dismiss it; only Continue advances. An unlock and the first Skill Point in one commit present one at a time, unlock first.
   - **Coordination**: background keeps the announcement open, ignores acknowledgement while backgrounded and advances into the background-resume gate without resuming timing; a boss victory that earns the first Skill Point shows its recap first and the spotlight only after the recap's Continue; a recap cancelled by backgrounding keeps the spotlight for its recovery and presents it once.
   - **Contracts**: exact EN/DE/RU copy, 44/48 px action minimum heights, reduced-motion rules, interactive spotlight target style.
2. **`Issue123PresentationRenderedLayoutTests.cs`** with `ChromiumLayoutHarness.cs` (new `presentation` probe; terminal probe extended with the advice card): real markup after a real committed submission at 320x480, 320x640, 384x744 and 744x384; EN/DE/RU; light, dark and 130% root font size; reduced motion on and off. Measured: exactly one dialog, inert main (and inert header for unlocks), no keypad, answer field or Menu hit underneath, no horizontal overflow, heading visible at open, every action at least 44x44 px, fully visible, unclipped and uncovered after being scrolled into view; the spotlighted header Upgrade control fully visible, enabled, not covered by the card and the hit target at its centre. The guided terminal keeps the Issue #117 contract: at ordinary text sizes header, status and Close stay pinned and Close is tappable at open, and Got it and purchase buttons are reachable.
3. **Updated contracts**: `Issue125GameMenuTests.FirstLevelUp_IsAGenuinePurchaseOpportunity_AndRevealsUpgradeInHeaderAndMenu` now dismisses the spotlight with Later before opening the menu (the menu never stacks on it); its discovery assertions are unchanged. The shared `MenuFixture` gained opt-in synthetic D10 Addition evidence (the synthetic learner now answers the authoritative mastery read from its own rows) and a pending boss victory.

**Defects found**: the previous draft awaited a user-confirmation `TaskCompletionSource` inside `Submit`, so the formerly passing Issue #125 first-level-up test hung on `SubmitAsync` and, in the app, kept the spotlighted Upgrade button disabled (`_isSubmitting`). Bounded runs of the new tests turn such a regression into a timeout failure instead of a hang. The first rendered run found that the first advice-card draft pushed the terminal's pinned Close out of view at 320x640 and 744x384; the advice is now one compact row and the Issue #117 contract holds.

**Evidence boundaries**: as in section 41. The gate is in-memory: a process death while a presentation is visible loses it without repeating it; guaranteed delivery would need persisted presentation state, which is out of scope.

### PR #131 review remediation

`Issue123PresentationGateTests` additionally covers unrelated Upgrade read cancellation, disposal and failure while an arithmetic unlock commits; the unlock remains held until Continue, including the foreground resume gate. Delayed refreshes exercise learner reset, Home disposal, backgrounding and a newer authoritative gameplay reset epoch. Failed guided Terminal initialization restores the existing accessible Open Upgrades / Later spotlight without releasing the answer; retry followed by Close or explicit Later advances exactly once, with input isolated and fresh next-fact timing. Synthetic prerequisite evidence also drives real Stage 2→3 and Stage 3→4 commits through the unchanged authoritative unlock policy, checking the matching announcement, Continue, one commit and no repeated notification. EN/DE/RU descriptions congratulate availability without claiming demonstrated mastery.

**Release instability investigation**: preserve the previous candidate `eb184d0eeadd75ef0caa1815e8ef031814286c01` evidence: Core Release attempt 1 failed with `ObjectDisposedException` in `SqliteGameplayStoreSchemaTests.SchemaV1_SuppressedReceipt_DoesNotRequireFabricatedCombatTransition`; attempt 2 passed 5652/5652. This is historical agent-reported evidence recorded in [PR #131](https://github.com/Tachiguro/MathFirst/pull/131), not a reproduced failure or proven attribution. The Issue #123 gate and rendered classes each reuse the Issue #125 suite/fixture; their distinct default xUnit collections can overlap the schema class. Fixture disposal awaits Home teardown and its tracked refresh, disposes services/store, then formerly called process-global `ClearAllPools`; suite disposal called it again. Thus the new users increased cross-collection global clearing. The provider's [10.0.11 pool implementation](https://github.com/dotnet/efcore/blob/v10.0.11/src/Microsoft.Data.Sqlite.Core/SqliteConnectionPool.cs) disposes idle handles and marks active connections non-poolable when clearing; that mechanism alone does not prove the historical active-handle exception's interleaving.

`Issue123FixtureIsolationTests` deterministically demonstrated both cleanup paths closing another database's idle pooled handle (two RED failures). The bounded correction removes those global clears and makes the fixture's short-lived seed connection non-pooled; production `SqliteGameplayStore.Dispose` already clears its own pool. Both GREEN cases retain the unrelated handle and verify query usability plus exclusive Windows file access or successful cleanup of the fixture database. These tests reuse the existing nonparallel SQLite isolation collection to exclude other legacy global clearers; assembly-wide parallelism, production SQLite concurrency and persistence contracts are unchanged. Other suites still call `ClearAllPools`, and the original Release flake remains unattributed; passing validation does not establish that the suite-wide risk is eliminated.

---

## 43. Issue #126 Incremental 0..N Addition Progression (ADR-0014)

[Issue #126](https://github.com/Tachiguro/MathFirst/issues/126) replaces the post-`ADD-D10` structured Addition families with incremental Dense frontiers ([ADR-0014](decisions/ADR-0014-incremental-addition-operand-frontier.md)). Evidence lives in `tests/MathFirst.Core.Tests/`; every test uses synthetic fixtures, temporary SQLite databases and fake clocks, never real learner data.

**Baseline characterization** (pre-change `main@9952624`, read-only, from a copy of the built Domain assembly): `BandIndex 10` was `ADD-P1-ANCHOR` (Structured, 81 facts starting `add:10+10, add:10+20, add:20+10, add:10+30`), `BandIndex 14` was `ADD-P2-ANCHOR` (`add:100+100, add:100+200`, ...), the Guided ceiling went from 20 (D10) to 180, and Addition ended at structured band 125.

1. **`Issue126IncrementalAdditionCurriculumTests.cs`** (pure domain/application):
   - `N = 1` and `N = 2` frontiers including zero; `ADD-D01..ADD-D10` byte-identical to the baseline (SHA-256 digest of IDs, kinds and frontiers) and to the generator; the 121 D10 mastery facts and the `10 + 10` boundary are unchanged.
   - Bands 10, 11, 12, 13, 99, 100, 999 and 1000 are exactly the max-operand rings (`ADD-D11` 23, `ADD-D12` 25, `ADD-D13` 27 ... `ADD-D1001` 2003 facts) in canonical order, Dense, with both orders, zero operands and `N + N`.
   - No tens-anchor jump: through `ADD-D19` no `10 + 20`, `20 + 80`, `60 + 60` or `90 + 90`; each first appears in the band of its larger operand; the maximum operand of band `B` is `B + 1` for the first 200 bands.
   - The cumulative prefix through band 120 is exactly the complete square with unique canonical IDs.
   - Analytic ownership matches the materialized prefix-scan oracle through band 80; non-canonical, foreign and out-of-bound IDs (leading zeros, signs, whitespace, `ADD:`, `add:46340+0`, 11-digit operands) have no owner.
   - Synthetic legacy reinterpretation: `add:20+80` is ineligible at `BandIndex 10` and owned by band 79; `add:60+60` becomes eligible at band 59.
   - The closed-form Guided ceiling equals the complete prefix scan for bands 0..150 (20 at D10, 22 at D11).
   - Bounded work: with a counting band factory, 858 eligibility checks, an owned-frontier read and a Guided gate at `BandIndex 5000` each generate only band 5000, once.
   - Resource bound: `ADD-D46339` (92,679 facts) exists, band 46339 does not; `(N + 1)^2` fits `Int32`; a fully correct learner on the last band does not advance.
   - Dense advancement at bands 10, 11, 12 and 99 requires full current-band coverage and `C · 10 ≥ N · 9` (21/23, 23/25, 25/27, 181/201) and advances with slow, never-fluent answers; attempts before the band start never count.
   - Subtraction (bands 0..135), Multiplication and Division (0..32) are bit-for-bit identical to the baseline digests, including their terminal bands.
2. **`Issue126IncrementalAdditionPersonaTests.cs`** (real `TrainingSession`, temporary SQLite, fake clock; Addition-only Custom practice unless noted):

| Persona | Script | Pinned Addition advancements (`band@attempt`) | Asserted |
|---|---|---|---|
| Fast accurate | all correct, 800 ms | `…,10@121,11@144,12@169,13@196` | every new fact of D11 (23), D12 (25), D13 (27) attempted before advancing; no fact above the current `N` |
| Slow consistently correct | all correct, 12,000 ms | identical to fast | identical fact sequence |
| Weak facts | `4 + 1` wrong ×3, `11 + 5` wrong ×4 | `…,4@32,…,10@128,11@155,12@180,13@207` | both remediated (Remediation role, never an immediate repeat), recovered, still eligible at N = 14 |
| Cold restart | 150 + 70 attempts | — | two independent databases produce identical traces before and after reopening (no file copy); same final band as one 220-attempt session |
| Legacy `BandIndex 10` (CurriculumManaged, Stage 2) | all correct | `11@45,12@95` | resumes at N = 11, never presents seeded `add:20+80`, `add:60+60`, `add:10+20`; those rows keep their item and FSRS state |
| Legacy `BandIndex 12` at Stage 2/3/4 | every fourth encounter of a fact wrong | — | earned stage and every unlocked operation kept; Addition resumes at N = 13 |
| High frontier `BandIndex 59` (N = 60, 121 facts) | all correct | `60@121` | every New presentation is a never-attempted fact; stored attempt totals equal presentations |
| 100-fact trace | `4 + 1` wrong once | — | bitwise identical across runs; printed with band IDs, roles and advancements |

   `SqliteEvidence_ForAFrontierLargerThanOneParameterBatch_IsCompleteAndOrdinallyOrdered` seeds a synthetic `BandIndex 249` (N = 250, 501 facts, three 200-ID statements): the latest in-band attempt per fact, ordered by ordinal `FactId`, ignoring pre-band attempts, and all 501 materialized current-band candidates are returned.

3. **Adapted suites**: tests that used Addition's former structured band as a generic structured fixture now use `SUB-P1-ANCHOR` (`BandAdvancementEvaluatorTests`, `IndependentSelectorTests`, `AdaptiveRatingFluencySchemaV6Tests`, `ProgressionCoherenceAuditTests`); `StructuredCurriculumTests` checks the Subtraction inverses against an independent ADR-0003 additive-core oracle; ownership, terminal-band, diagnostics and conformance tests assert the incremental bands, the resource bound and the new Dense capacity; `CurriculumInvariantPropertyTests` checks bands 0..299 plus the terminal band instead of enumerating ~2.1 billion facts. The 482-attempt benchmark is unchanged and now ends at `ADD-D10 -> ADD-D11` (ceiling 20 -> 22). Two Issue #114 pins moved with the post-D10 content: WeakNearD10 Stage 2 160 -> 162, MixedLearner Stage 4 723 -> 753; all other Issue #114 pins are unchanged.

**Test isolation**: the Issue #126 suites never call the process-global `SqliteConnection.ClearAllPools()` (see §42); every store is disposed, which clears its own pool, and raw seed connections are non-pooled. An earlier draft that cleared all pools and copied a WAL-mode database file failed `FixtureCleanup_PreservesUnrelatedPooledConnection` and its own restart comparison once in a full Debug run; both causes were removed.

**Mutation check**: restoring the 64-row cap on the SQLite current-band candidate read makes the high-frontier persona fail (119 of 240 New presentations re-offered an already practiced fact) and the batched evidence test fail (only 64 of 501 current-band candidates); the change was reverted and both pass again.

**Evidence boundaries**: synthetic scripted personas, not studies of real learners. No real learner database was opened. Only Core automated tests and native builds were run; physical Android gameplay and on-device performance at large `N` are not verified. Bands far beyond the personas (up to the resource bound) are verified structurally, not by playing them.

---

## 44. Issue #134 Combat HUD Readability and Earned Critical Strike Radar

[Issue #134](https://github.com/Tachiguro/MathFirst/issues/134) reorganizes the opponent section, removes the duplicated player HP text, shows authoritative shield recharge progress, hides the Critical Strike radar until a rank is purchased and fixes the radar arc jumping on rerender. It is a presentation change: damage, HP, shields and their recharge rule, XP, Skill Point costs, purchase eligibility, answer timing, latency capture, the critical-window threshold, FSRS, curriculum and the persistence schema are unchanged. Every test uses synthetic view models, an in-memory learner, temporary SQLite gameplay stores and step or fake clocks, never real learner data.

1. **`Issue134HudPresentationTests.cs`** (real `CyberDefenseHud` through `HtmlRenderer`; real `Home` through the Issue #125 `MenuFixture` with `StepClock`):
   - **Opponent HP**: numeric `current / max` in EN/DE/RU (`HP: 2 / 2`, `KP: 1 / 2`, `ОЗ: 7 / 12`), tiny and large synthetic ranges (`37 / 120`, `1 / 999`), no `% HP`, a bar width equal to the rounded ratio and `aria-valuenow/min/max/valuetext` with the real values, for normal opponents and bosses.
   - **Hierarchy**: the single `<h2>` name sits in the top bar with the Sector tag and the wave counter or sector-boss badge; description and HP stay in the stage, the HP row after the description; region label and image `alt` keep the name.
   - **Player panel**: the localized player HP text is visible exactly once; the panel and progress bar keep it as their accessible name and values; shield slots and Level/XP are unchanged.
   - **Shield recharge**: while a shield is down, a progress bar carries the run state's `ShieldRechargeUnits` over `CyberDefenseFirewallPolicy.RechargeThresholdUnits` (`Shield recharge: 12 / 30`, `Schildaufladung: 29 / 30`, `Перезарядка щита: 0 / 30`) with a matching fill; full shields and no capacity show none.
   - **Radar entitlement**: no radar for an unknown or zero rank, a radar for ranks 1 and 2; telemetry and both HP bars never depend on it. The arc still ends at the unchanged window. Home: a Level 12 learner who could afford Critical Strike sees no radar; buying rank 1 through the real terminal during a question reveals it without changing the question, expression or commits; without an authoritative terminal snapshot the rank is unknown and no radar renders.
   - **Radar timing**: rerenders within one running segment (digits typed at 1.5, 2.2 and 2.9 s) keep the arc markup byte-identical; pausing binds a new segment at the frozen elapsed time with `animation-play-state: paused`, rerenders while paused change nothing, resume and a new task start new segments. Home: with a multi-digit answer (`BandIndex 59`, every fact contains 60) typing the first digit and rerendering keep the arc, task, fact revision, ready timestamp and critical window unchanged while the active clock reads 0, 1300, 1750 ms; completing the answer commits once with latency 2000 ms. Opening the Upgrade Terminal freezes the arc at -900 ms for 5 simulated seconds and closing resumes from 900 ms.
2. **`Issue134RenderedLayoutTests.cs`** with `ChromiumLayoutHarness.cs` (new `combat` and `radar` probes):
   - **Matrix**: real Home markup at 320x640, 360x780, 384x744, 320x480 and 744x384; EN/DE/RU; light, dark and 130% root text; reduced motion on and off; a fresh learner, a purchased rank 1 with a damaged opponent, the Sector 1 boss, a Sector 7 run with Firewall shields and rank 2, a downed shield with 12 recharge units, a Sector 4 sector boss, and a synthetic stress variant with a 40-character name and an overlong description.
   - **Measured**: no horizontal overflow; name, Sector and wave inside the top bar, unclipped, without text overflow and with at least 4.5:1 contrast against the bar; shipped names on one line and never truncated (the stress name stays within two lines); the description at most two whole lines inside the stage; the numeric HP text equal to the meter's accessible value, unclipped, below the description and at the bottom of the stage; an artwork area at least the former 90–140 px box, the artwork not cut by the stage and not overlapping any text (6 px allowance only while the hover animation runs); one unclipped player HP value; the radar present exactly for a purchased rank; the recharge bar present exactly while a shield is down, unclipped and inside the panel.
   - **Math workspace**: within each viewport, language, theme and text size the expression row, answer field, keypad keys, Stage strip, header and top region are identical (0.5 px) for every variant, and the expression row and first keypad key match the positions measured with the same harness at `main@4529cd9` (1 px).
   - **Radar animation**: a sequence of real HUD renders is replayed against the running arc the way Blazor's diff does (same segment patched in place, a new segment replaces the element), advancing only running animations. Expected arc progress equals active time over a 6 s window after the first and second digit, a pause, a rerender while paused (5 s passing), resume and a further digit; the arc is `paused` exactly while timing is suspended. Under reduced motion the earned arc has no animation and rank 0 shows no arc.
3. **Updated contracts**: tests that pinned the former layout (artwork box `clamp(90px, 16vh, 140px)` and absolute narrow artwork, unclamped description, the duplicated HP title, an always-present radar) now assert the new contract (`CyberDefenseUiContractTests`, `CyberDefenseHudResponsiveStyleTests`, `CyberDefenseHudRenderingTests`). `Issue122HomeHudTests.HomeOptions` gained opt-in purchased Critical Strike ranks and a synthetic run-state seed. The harness reads Chromium's DOM dump as UTF-8 so Cyrillic text is compared correctly.

**RED/GREEN**: against the base markup with behavior-less `CriticalStrikeRank` and `IsTimingActive` parameters, 29 of 33 focused tests failed: 27 on assertions (`100% HP` instead of `HP: 2 / 2`, the name outside the top bar, two visible player HP texts, a radar at rank 0, an unpaused arc, 3,045 and 3,020 rendered layout violations) and 2 large-range HP cases on a test-helper construction error that was then corrected (their sibling cases failed on the same markup). The four passing cases are guards (unchanged policies, radar at ranks 1/2, exhausted arc). The Chromium replay reproduced the reported jump: after the first digit at 1.5 s of a 6 s window the arc showed 0.50 instead of 0.25, 0.83 at a pause and 1.00 (exhausted) after a paused rerender. All 33 pass after the change. The shield recharge indicator and its tests (one component theory, the downed-shield rendered variant) were added after this RED/GREEN cycle and have no RED evidence; all 36 focused tests pass. A first visual check found white names on the light theme's top bar; the bar now belongs to the dark battle screen and the contrast assertion was added. **Mutation check**: giving the top bar the theme surface again fails 360 scenarios per motion setting (light theme name contrast 1.0:1); the change was reverted.

**Evidence boundaries**: Chromium on Windows is not Android System WebView; animation timing is replayed by advancing CSS animations, not observed over wall time on a device; 130% root font size approximates but is not Android font scaling; screen-reader output is verified as markup semantics, not with TalkBack. No device, APK or real learner data was used. Physical Android acceptance requires a separate owner-authorized device retest.

---

## 45. Issue #136 Compact Player Status, Full Opponent Intel and Presentation Regressions

[Issue #136](https://github.com/Tachiguro/MathFirst/issues/136) lets the opponent description use the free stage height, reorders the player status (Level/XP, shields, HP) into compact aligned meters with a heart, a shield and an upward XP icon, shows the shield count whenever capacity exists and separates it from the recharge units, and fixes the tutorial replayed from the cyber main menu showing the menu instead of the game field. It is a presentation change: combat, shield recharge, XP/Level, Skill Points, purchases, answer timing, the ManualPause/resume gate, the Issue #121 ceremony and acknowledgement barrier, FSRS, curriculum and the persistence schema are unchanged. Every test uses synthetic view models, an in-memory learner, temporary SQLite gameplay stores and step or fake clocks, never real learner data.

1. **`Issue136PlayerStatusPresentationTests.cs`** (real `CyberDefenseHud` through `HtmlRenderer`, EN/DE/RU):
   - **Hierarchy**: the XP row (upward arrow, level, XP meter, `4 / 121`) comes before the shield row and the HP row (heart, HP meter, `73 / 100`); the arrow appears only in the XP row; the localized `HP: 73 / 100` stays the panel's and the HP meter's accessible name, and the XP meter keeps its localized `aria-valuetext`.
   - **Shields**: capacity 1 with 0 active and capacity 3 with 2 active show one shield icon (`shield-broken` at 0, `shield-intact` otherwise) and `active / capacity` with the `role="meter"` values; while a shield is down the recharge meter carries the run state's units over `RechargeThresholdUnits`, and a separate `shield-recharge-value` with its charging icon shows `units / 30` after the count. Full shields show icon and count without recharge; capacity 0 shows no shield icon, count or recharge and keeps the row reserved.
   - **Large values**: `Lv. 999` with `12345 / 15000` and `Ур. 4321` with `9999 / 10001` are rendered with their real numbers and meter values.
2. **`Issue136TutorialReplayTests.cs`** (real `Home`, Issue #125 `MenuFixture`, `StepClock`):
   - **Menu replay**: after `OpenTutorialFromMenu` the tutorial is the only dialog, no menu is rendered, and the inert, `aria-hidden` training card contains the HUD, player panel, expression with the current operands, answer field and keypad; each spotlight step (`enemy-hud`, `expression-keypad`, `system-integrity`, also after Back) targets an element that is actually rendered. Keypad, typing, a direct `Submit`, Enter and Back reach nothing over 20 simulated seconds: no attempt, no commit, unchanged question and gate activation, frozen active time (700 ms). Skip, Finish (refused before the last step) and Skip from an earlier step return the menu, not inert, with focus on Continue; only Continue resumes, once, at 700 ms.
   - **Settings replay** while the menu is open (Home unmounted and remounted) shows the same field and returns to the paused menu at the frozen time; the first-start tutorial on a running gate keeps showing the field (guard).
3. **`CyberDefenseHomePresentationTests.Issue136_OneSectorCompletion_PresentsOneVictoryAndOneRecapHeading`** (Issue #121 fixture, fake delays, temporary SQLite store): one sector completion shows one victory card (`Boss defeated!`, no recap heading), then one recap with exactly one `Sector 1 complete` heading, one dialog and one Continue; after Continue, with and without a Home remount, a background/foreground cycle and three further answers there is no further ceremony, one victory in total and the stage sequence `Victory, Recap, None`. *(Since Issue #138 renamed `…PresentsOneBossResultCardWithOneCompletionHeading`: one combined card and the stage sequence `Recap, None`; see section 46.)*
4. **`Issue136RenderedLayoutTests.cs`** with `ChromiumLayoutHarness.cs` (new `status` and `tutorial` probes; the tutorial's scoped CSS is now loaded):
   - **Opponent description**: real Home markup at 320x640, 360x780, 384x744, 320x480 and 744x384; EN/DE/RU; light, dark and 130% root text; reduced motion on and off; a normal opponent, the Sector 1 boss and the Sector 4 sector boss, each with the shipped description, the longest shipped description of that language and a synthetic overlong text. Measured: whole lines only (at least one), inside the stage and above the numeric HP row, unclipped, not reaching into the artwork area; the text is never cut while all of it fits above the HP row, and an ellipsis appears only when not even one more line fits; HP row at the bottom, artwork neither cut nor under text.
   - **Player status**: the same viewports, languages, themes and motion settings with no shield, a full shield, a depleted shield with 12 recharge units, 2 of 3 shields with 29 units and Critical Strike rank 2, and that state with `Lv. 999` and its real four-digit XP requirement and with a synthetic five-digit `12345 / 15000`. Measured: rows stacked XP, shields, HP; heart and shield icon at the left edge of the status column, heart before the HP meter, arrow before the level; the shield count `active / capacity` exactly when capacity exists and the recharge meter and units exactly while a shield is down, in reading order; the XP, recharge and HP meters share start, width and height, take at most 75% of the status column (at least 40% at the default text size for shipped values, about half where it fits) and never fall below 24 px; every icon, label, meter and value inside the panel, unclipped, without text overflow and without overlapping another part or the radar.
   - **Tutorial replay**: real Home markup after `OpenTutorialFromMenu` for all four steps at 320x640, 360x780 and 384x744, EN/DE/RU, dark and light with 130% text. Measured: one dialog, no menu, the expected spotlight target rendered, the tutorial heading visible, the HUD, opponent scene, player panel, expression, answer field and keypad rendered, displayed and inert behind it, the opponent scene on screen, and no keypad key, answer field or Menu button hittable.
   - **Math workspace**: within each viewport, language, theme and text size the expression row, answer field, keypad keys, Stage strip, header and top region are identical (0.5 px) for every description and status variant and match the `main@4529cd9` positions recorded in section 44 (1 px).
5. **Updated contracts**: tests that pinned the former layout now assert the new one: the two-line description (`CyberDefenseHudResponsiveStyleTests`, `Issue134RenderedLayoutTests`), the HP-before-XP order (`Issue122PlayerProgressHudTests`, `Issue122RenderedLayoutTests`), the visible `HP: x / y` and `x / y XP` texts (`CyberDefenseHudRenderingTests`, `Issue122PlayerProgressHudTests`, `Issue122HomeHudTests`, `Issue134HudPresentationTests`), one shield badge per slot (`CyberDefenseHudRenderingTests`, `Issue134HudPresentationTests`), the flex status rows (`CyberDefenseUiContractTests`, `CyberDefenseHudResponsiveStyleTests`) and the menu or pause gate rendered inert under the replayed tutorial (`Issue125GameMenuTests`, `SpotlightTutorialLifecycleTests`).

**RED/GREEN**: the final 24 focused tests were run against the unchanged production markup and CSS of `main@e20c7f6`: 19 failed on assertions, none on compilation or fixture errors (two dialogs and no game field under the menu tutorial, 630 rendered violations; shipped descriptions cut to two lines with 42 to 79 px free above the HP row, 474; missing XP/HP icons and the HP-before-XP order, 540; one shield badge per slot and no separate recharge units). The five that passed are guards (single icon at capacity 1, no shield status without capacity, first-start tutorial field) and the two sector-completion sequence cases. All 24 pass after the change. The first draft was refined while making the tests pass: at 320 px with 130% text and the radar, the localized `HP: 100 / 100` and `… XP` values left the meters at 20 to 39% of the status width and pushed realistic Level 999 values into the radar, so the visible values became numbers beside their icons (the localized texts stay the accessible names), the phone side padding and gaps were reduced and the meter minimum lowered to 1.25rem. The overlong synthetic description fits completely in the wide landscape stage, so the test does not require an ellipsis there.

**Sector completion: NOT_REPRODUCED.** Examined: `CyberDefenseCeremony.razor` (one heading per stage: `CyberDefense_Victory`, then `CyberDefense_RecapTitle`), `CyberDefensePresentationSequence` (victory for 2 s, then the recap, Continue after 3 s; acknowledged receipts recorded per reset epoch), `Home.razor` (`ShowCommittedCeremonyAsync`, `CompleteCommittedOutcomeAsync`, `ResumeCommittedAnswerAsync`, `ScheduleCommittedAnswerRecovery`, `OnAppForegroundChanged` and the `OnInitializedAsync` re-entry), `CyberDefenseCombatCoordinator.RecoveredPresentationReceipt` (pending intents only) and all EN/DE/RU strings (`Sektor {0} abgeschlossen` is the only completion text). One completion presents one victory card and one recap. The only re-presentation is the unchanged Issue #121 recovery: a recap cancelled before its Continue (backgrounding, disposal, mode change, failed revalidation) is shown again, victory card included, until it is acknowledged (section 39). Changing that would change the acknowledgement and recovery contract and was not done.

**Evidence boundaries**: Chromium on Windows is not Android System WebView. The description fit relies on CSS size container queries (Chromium 105+) and the status alignment on CSS subgrid (Chromium 117+); the two-line and per-row fallbacks for older engines were not tested. 130% root font size approximates but is not Android font scaling; screen-reader behavior is verified as markup semantics, not with TalkBack; hit targets are measured geometry, not touch input. No device, APK or real learner data was used. Physical Android acceptance requires a separate owner-authorized device retest.

---

## 46. Issue #138 Single Animated Boss Result Card and Visible HP Label

[Issue #138](https://github.com/Tachiguro/MathFirst/issues/138) replaces the three-phase boss presentation (a standalone `Boss defeated!` screen for 2 s, then the recap without Continue, then the same recap with Continue after 3 s) with ONE persistent boss result card, and adds a visible `HP` label to the player HP row. It is a presentation change: receipts, reset epochs, generation/current-context revalidation, the single idempotent acknowledgement, recovery, cancellation and disposal, recap metrics, XP, combat, timing authority and the persistence schema are unchanged. System Restart keeps its 3 s Continue reveal. Every test uses synthetic receipts, fake delay clocks, an in-memory learner and temporary SQLite gameplay stores, never real learner data.

1. **`Issue138BossResultCardTests.cs`**:
   - **Sequence**: the very first `Changed` of a sector completion is already `(Recap, CanContinue, recap)`; the only timer is the 2 s revalidation tick. 64 parallel immediate taps on that first presentation are accepted exactly once and the receipt is recorded as acknowledged; 60 simulated seconds of ticks neither dismiss, replace nor re-identify the card; a cancelled, unacknowledged card is recovered as the same combined card under a new identity (the stale id is rejected); System Restart still waits for its 3 s reveal.
   - **Rendering** (real `CyberDefenseCeremony`, EN/DE/RU): one dialog and one card containing, in order, the `Boss defeated!` heading (`h2`, focus target), a decorative `aria-hidden` flourish, the `Sector 1 complete` heading (`h3`), the five real recap metrics and one enabled Continue; `aria-labelledby` names both headings. An unavailable recap shows the localized unavailable text on the same card with Continue; System Restart has no victory heading or flourish.
   - **Animation CSS**: the card's `ceremony-victory` keyframes animate only frame glow (no `transform` or `opacity`, so no content moves, scales or fades), no animation is infinite, the flourish ignores pointer events, and under `prefers-reduced-motion: reduce` the card animation is `none` and the flourish is not displayed.
   - **HP label** (real `CyberDefenseHud`, EN/DE/RU): `[heart] HP [meter] 73 / 100` in that order; the label is `aria-hidden` because the localized `HP/KP/ОЗ: 73 / 100` remains the panel's and meter's accessible name.
2. **`CyberDefenseHomePresentationTests.Issue138_BossCompletion_FirstRenderIsTheCompleteResultCard_AndImmediateContinueAdvancesOnce`** (real `Home`): the first presented ceremony stage is `(Recap, CanContinue)`; the rendered page has one overlay and dialog with `Boss defeated!`, `Sector 1 complete`, the recap metrics and an enabled Continue while the practice surface is inert and timing paused. *(Since Issue #152, section 51, the transient boss-defeat combat effect completes on the combat surface before this single result card opens, and no combat effect renders inside the card.)* Continue without any elapsed timer advances the question once; further Continue and Enter change nothing, and XP, run state, attempts and learner commits are unchanged.
3. **Updated contracts**: `CyberDefensePresentationSequenceTests`, `CyberDefenseHomePresentationTests` (the shared fixture now counts presentations as entries into `Recap`, and `RevealContinue` elapses no delay for the boss), `CyberDefenseCeremonyRenderingTests` and `SpotlightTutorialLifecycleTests` assert the single card instead of the removed `Victory` stage. The early-tap rejection and the "before reveal" invalidation cases now use System Restart, the only presentation with a reveal delay.
4. **Rendered layout**: `Issue121CeremonyRenderedLayoutTests` (now also 360x780) checks the boss card with large synthetic numbers and the unavailable recap with Continue present, reachable, uncovered by the flourish and inside the card, and the card animation `ceremony-victory` (or `none` under reduced motion; System Restart always `none`). `Issue136RenderedLayoutTests.PlayerStatus_…` additionally measures the `HP` label: text `HP`, between heart and HP meter, in the level label's column, unclipped and not overlapping, at 320/360/384 px, 320x480 and landscape, EN/DE/RU, light/dark/130% text, shields recharging, earned radar and large XP values, with the math workspace geometry unchanged.

**RED/GREEN**: the 15 focused Issue #138 tests were first run against the unchanged production code of `main@e21060f`: 13 failed on assertions, none on compilation (first stage `Victory` without Continue; the recap card without `Boss defeated!`; 0 of 64 immediate taps accepted; the 2 s victory delay followed by a recap without Continue; no flourish or reduced-motion rule; no HP label). The two that passed are System Restart guards. All pass after the change. The Chromium extensions were run GREEN only.

**Evidence boundaries**: fake delays prove sequencing, not wall-clock behavior on a device; the animation is verified as CSS rules and computed `animation-name` in headless Chromium on Windows, not as perceived motion or flashing on Android System WebView; 130% root text approximates Android font scaling; screen-reader behavior is verified as markup semantics, not with TalkBack. No device, APK or real learner data was used. Physical Android acceptance requires a separate owner-authorized device retest.

---

## 47. Issue #139 Menu-Only Upgrade Terminal Access and Five-Step Tutorial & Help

[Issue #139](https://github.com/Tachiguro/MathFirst/issues/139) removed the separate top-right Upgrade navigation button, its SP badge, and the obsolete header spotlight target. The Upgrade Terminal action moved inside Main Menu directly below "Tutorial & Help", guarded by `IsUpgradeDiscovered`. First-upgrade onboarding (`UpgradeSpotlight`) instructs "Menu → Upgrade Terminal" in EN/DE/RU. Replayable Tutorial & Help (`CyberDefenseTutorial`) grew from 3 to 5 numbered guidance steps about enemy status, the math task and keypad, system integrity, Upgrade Terminal access, and real combat abilities. The three-step first-run sequence remained in place.

1. **`Issue139MenuUpgradeTutorialTests.cs`**:
   - **Header invariants**: the header contains one Main Menu control and omits the former `upgrade-nav-btn`, `header-sp-badge`, and `upgrade-header` spotlight target. Issue #146 extends the assertions to cover the discovered Game Hub before Main Menu.
   - **Menu Upgrade Terminal**: verified that `pause-upgrade-btn` is rendered inside the paused Game Menu immediately below `pause-tutorial-btn`, visible only when `IsUpgradeDiscovered` is true, and absent before first discovery.
   - **Truthful Upgrade Spotlight**: verified that the one-time spotlight overlay contains localized copy pointing to "Menu → Upgrade Terminal", does not set `ActiveSpotlightTarget` to `upgrade-header`, and preserves the "Later" and "Open Upgrades" choices and the committed-answer barrier.
   - **Five-step Tutorial Replay**: verified that replaying the tutorial from the menu offers 5 numbered steps with proper step bounds and localized titles/bodies, explains real combat mechanics truthfully, and preserves accessible navigation (Next, Back, Skip, Finish).
   - **Three-step First-Run Onboarding**: verified that first-time onboarding remains concise (3 steps: Enemy, Keypad, System Integrity) with `IsManualReplay` false.
2. **Updated Contract Tests**:
   - `Issue122HomeHudTests`, `Issue125GameMenuTests`, `Issue123PresentationGateTests`, `SpotlightTutorialLifecycleTests`, `Issue136TutorialReplayTests`, and `CyberDefenseHomePresentationTests` updated to assert header upgrade removal, menu placement, 5-step manual replay, and absence of the header spotlight target.
   - `Issue122RenderedLayoutTests` and `Issue123PresentationRenderedLayoutTests` updated to verify absence of `.upgrade-nav-btn` from header geometry comparisons and `spotlightTarget == null`.
3. **Evidence boundaries**: headless Chromium layout runs on Windows verify layout and geometry; 130% root text approximates Android font scaling; screen-reader behavior is verified as markup semantics. No device, APK or real learner data was used. Physical Android acceptance requires a separate owner-authorized device retest.

## 48. Issue #146 Game Hub and Main Menu Regression Coverage

[Issue #146](https://github.com/Tachiguro/MathFirst/issues/146) uses the real Home component, a synthetic learner, a temporary gameplay store, and a stepped clock.

- `Issue146GameHubTests` checks the single `ManualPause` transition, mutual exclusion, the terminal path from either menu, delayed and duplicate menu events, Back and Escape isolation, foreground return, Home remount, explicit Continue, and unchanged fact, attempts, progression, and elapsed answer time through menu navigation.
- `Issue125GameMenuTests` checks the header at real first discovery, including the committed-answer spotlight before the hub is offered. `Issue139MenuUpgradeTutorialTests` checks localized labels and order in EN/DE/RU, both menu contents, spotlight guidance, and the three-step first-run and five-step manual tutorial.
- `Issue125GameMenuRenderedLayoutTests` measures targets at 320, 360, and 384 CSS pixels plus short portrait and landscape sizes. The header test compares the same practice markup with and without the hub at default and 130% text, in both themes and with both motion preferences. The menu test brings each action into view and checks hit testing, clipping, horizontal overflow, and scrollability. Chromium measures CSS layout and accessible markup. Android WebView, device font scaling, and screen-reader output require separate device evidence.

## 49. Issue #143 Combat Effects and Opponent Disintegration

[Issue #143](https://github.com/Tachiguro/MathFirst/issues/143) adds one transient visual per newly applied combat receipt. The receipt's transition identifies the defeated wave or boss even when the authoritative HUD has already advanced. A normal hit lasts 340 ms with five sparks, a critical hit 460 ms with eight, a normal defeat 580 ms with nine fragments, and a boss collapse 820 ms with twelve. Shield and incoming damage cues last 420 ms. Reduced Motion keeps static cues and hides moving fragments and defeated artwork. *(Superseded in part by Issue #152, section 51: boss-defeat and incoming damage/shield/miss effects now complete visibly on the combat surface before the boss result card or answer-feedback dialog opens, and floating damage badges are replaced by clean standalone unboxed numbers.)*

- `Issue143CombatEffectTests` uses the real Home component, synthetic receipt and run data, and a controlled clock. The tests cover fresh hits and criticals, actual shield absorption and HP loss, both defeat paths, the next opponent's artwork, replacement and cancellation, reset and Home remount, and sequential boss-defeat completion before an immediately actionable boss recap with no fresh combat effect on recovery. Existing presentation tests cover System Restart.
- The Chromium probe samples animation frames and checks loaded artwork, particle bounds, geometry with and without the decoration, hit targets (active during non-blocking hits/defeats and inert during sequenced incoming/boss effects), and Reduced Motion in representative EN/DE/RU phone layouts at 320, 360, and 384 CSS pixels, plus short portrait and landscape, both themes, and 130% root text. The probe uses repository artwork and a temporary browser profile. Perceived motion, Android WebView performance, and native font scaling still require owner device acceptance.

## 50. Issue #144 Combat Sound and Audio Preference

- Gate C finding F1 is covered by both remount variants of the Issue #136 boss-card test (`Issue136_OneSectorCompletion_PresentsOneBossResultCardWithOneCompletionHeading`). Since Issue #152 (section 51), the controlled visual clock verifies that the 820 ms boss-defeat effect plays on the combat surface first while `Ceremony.Stage` remains `None`, and advancing the clock to 820 ms removes the transient effect and opens one persistent boss result card with immediate `Continue` that stays byte-identical across revalidation ticks until `Continue` is pressed.
- The Home integration tests in `Issue143CombatEffectTests` combine the real combat receipt path, a synthetic learner store, and a recording playback driver. They cover all six cue categories, the deterministic composite on partial shield absorption, playback after commit, failed learner and combat commits, learner-commit recovery, stale and duplicate receipts, rerender and Home remount, and the original visual behavior. A controlled clock verifies the single active lease and resource deadline. Sound Off and backgrounding cancel active and pending playback, and interruption or backend failure does not retry the accepted answer or queue the cue.
- `SoundPreferenceTests` links the production MAUI preference adapter against an in-memory, per-test substitute for the OS store. It verifies absent-key defaults, the four sound and haptic combinations, preservation of existing preferences, and full reset. `SettingsAchievementsRenderingTests` verifies the separate English, German, and Russian controls and the Settings UI reset.
- The native builds check Windows media and Android focus integration at compile time. The recording driver models interruption without operating a device or checking the native mixer. Audio routing, focus handoff, platform mute behavior, phone-speaker quality, and Android WebView visuals still require owner device acceptance. [Sound architecture and data boundary](PROJECT_STATE.md#cyber-defense-combat-sound)

## 51. Issue #152 Sequential Combat Presentation and Uninterrupted Gameplay

[Issue #152](https://github.com/Tachiguro/MathFirst/issues/152) separates transient Cyber Defense combat effects from modal recap and answer-feedback overlays, suppresses automatic intermediate 20-attempt practice check-in dialogs during active Cyber Defense combat, and replaces boxed floating damage badges with clean standalone animated numbers. Combat balancing, damage formulas, FSRS scheduling, curriculum progression, XP/SP awards, sound cues, preferences, and Learner/Gameplay SQLite schemas are unchanged. Every test uses synthetic learner/gameplay stores and controlled clocks only, never real learner data or wall-clock sleeps.

1. **`Issue152SequentialCombatPresentationTests.cs`** (real `Home`, synthetic in-memory learner, temporary `SqliteGameplayStore`, controlled `CombatEffectClock` and `ControlledDelayClock`):
   - **Sequential boss defeat**: final committed boss hit renders `data-combat-effect="boss-defeat"` inside `.scene-artwork-wrapper` on `CyberDefenseHud` with defeated boss artwork, projected `0 / 12` boss HP, and unboxed standalone damage (`-1`) while `Ceremony.Stage == None` and math/header/Back/Menu inputs remain blocked; advancing to `819 ms` keeps the effect on the combat surface without opening the card; advancing `+1 ms` (`820 ms`) removes `data-combat-effect` and presents ONE persistent boss result card (`Stage == Recap`) with `Continue` immediately enabled and zero combat effects inside the card; revalidation ticks neither dismiss nor replay anything, and 8 concurrent `Continue` taps advance `FactInstanceRevision` once with zero duplicate XP or attempts.
   - **Sequential incoming damage, shield absorption, timeout, and repeated-error teaching**: fresh committed incorrect answers and recovered timeouts keep `CyberDefenseHud` visible and `.practice-layout` / `.mathfirst-header` `inert` throughout pending learner commit, combat receipt consumption, and the `420 ms` `damage` / `shield` effect (preserving immediate persistence-failure Retry UI without premature feedback flashes), then remove the transient effect and open `IncorrectFeedback`, `TimeoutFeedback`, or `TeachingIntervention` cleanly, advancing only on explicit valid acknowledgement.
   - **Player defeat (`IsGameOver`) and terminal result summary**: fatal incoming damage keeps the combat surface visible and inert through pending persistence/consumption, renders `0 / 100` player HP from `TerminalRunSnapshot` for `420 ms`, removes the effect without flashing educational feedback while terminal presentation validation or summary loading is pending, and opens ONE persistent `SystemOverload` card with a truthful localized (EN/DE/RU) terminal summary (`CyberDefenseTerminalSummary`: committed-receipt `Run summary` via read-only `IGameplayStore.GetTerminalRunSummaryAsync`, or clearly scoped `Current session summary` fallback with run-specific reached sector without fabricating run totals), followed after explicit 3 s `Continue` acknowledgement by the required educational feedback with zero duplicate attempts or rewards.
   - **Uninterrupted active combat vs. Calm Mode check-ins**: 25 consecutive combat turns (both all-correct and with an incorrect 20th attempt) run without `SessionInteractionState.SessionCheckIn` or `.checkin-dialog` interruptions while preserving all 25 learner attempts, `PracticePosition`, and deliberately opened Main Menu `Progress & statistics` (`Session Summary`); Calm Mode (`CyberDefense: false`) preserves its 20-attempt `Practice Check-in` dialog unchanged.
   - **Lifecycle cancellation and recovery**: backgrounding during the `820 ms` boss-defeat effect cancels the transient timer, holds the committed answer, and recovers directly to the persistent boss result card on foreground return without replaying visual or sound effects; Home unmount/remount during the `420 ms` incoming damage effect recovers directly to `IncorrectFeedback` without replaying visual or sound effects; learner/gameplay reset during a sequenced boss effect cancels cleanly without opening a stale recap.
   - **Chromium rendered inspection (`combat-sequence` probe)**: measures real rendered HTML and production global + scoped CSS in headless Chromium at `320x568` (dark, `130%` root font size) and `360x640` (light) across `hit`, `critical`, `defeat`, `boss-effect`, `boss-recap`, `damage-effect`, and `damage-feedback` with Reduced Motion off and on. Verified: zero `.battle-feedback-badge` / `.feedback-badge-group` / `.badge-hit` / `.badge-crit` elements, transparent background (`rgba(0, 0, 0, 0)`), `0 px` border widths on all four sides, standalone `-N` text with non-empty accessible `aria-label`, visually distinct larger `crit-damage` typography, zero overlap with expression, answer input, numeric keypad, player HP, or enemy HP, no horizontal overflow, inert math controls during sequenced blocking effects, and reachable `Continue` targets on recap and feedback.
   - **Gate C F1 & F2 remediation coverage**:
     - `Issue152SequentialCombatPresentationTests` adds deterministic suspended-operation regressions (`F1_PendingSubmissionAndConsumption_NeverExposeIncorrectOrTeachingFeedbackBeforeCombatEffect`, `F1_PersistenceFailureAndTimeoutRecovery_PreservesRetryUiAndNeverFlashesTimeoutFeedbackBeforeEffect`, `F1_FatalDamage_NeverFlashesEducationalFeedbackBeforeEffectOrWhileTerminalValidationIsPending`, `F1_CancellationAndFailureRecovery_DuringPendingSubmissionAndTerminalValidation_NeverDeadlocksOrDuplicates`) plus authoritative terminal summary regressions (`F2_SystemOverload_WithCompleteRunReceiptHistory_ShowsAuthoritativeRunSummaryOnSingleCard`, `F2_SystemOverload_WhenRunReceiptHistoryIsUnavailable_FallsBackToClearlyScopedSessionSummaryWithoutFabricatingRunTotals`).
     - `CyberDefenseSectorRecapTests` adds `CyberDefenseTerminalSummary.FromReceipts` multi-sector run, prior-run exclusion, Calm Mode exclusion, corruption, and epoch/reset-fence fail-closed tests.
     - `CyberDefenseCeremonyRenderingTests` verifies localized EN/DE/RU rendering and invalid-count fail-closed behavior for both `Run` and `Session` terminal summaries.
     - `Issue121CeremonyRenderedLayoutTests` extends headless Chromium layout verification across all 5 mobile viewports, 3 locales, light/dark themes, 130% root text, and reduced motion to cover `SystemOverload` with wide `Run` and `Session` terminal summaries.
2. **Deliberately updated contracts**:
   - `CyberDefenseHomePresentationTests.Issue136_OneSectorCompletion_PresentsOneBossResultCardWithOneCompletionHeading` (Gate C F1 regression) updated to assert on-HUD `boss-defeat` through `819 ms`, removal at `820 ms`, and a single effect-free persistent boss result card stable across revalidation ticks.
   - `Issue143CombatEffectTests` updated where superseded by sequential incoming/boss completion, inert controls during blocking effects, and standalone `-N` numbers (preserving accessible `-N HP` / `BLOCKED` labels).
   - `CyberDefenseUiContractTests` and `UpgradeTerminalHomeIntegrationTests` updated for unboxed `damage-number` classes and `IsResolvingSubmissionPresentation` / `IsSequencingCombatEffect` `inert` guards.
   - The shared `CyberDefenseHomePresentationTests` fixture previously registered `TimeProvider.System`. Because `Submit` now awaits the sequenced boss-defeat effect, its tests that do not pass an explicit visual clock now use a test-only `ImmediateVisualClock` that completes visual timers immediately on the thread pool.
   - **Full-suite validation remediation (test harness)**: In the first exact-candidate Debug run (`fb5161103a0192153b83c43328f72b33d9e7991f`), `CyberDefenseHomePresentationTests.DisposalAndReentry_DoNotAdvanceDisposedView_AndReplayTheUnacknowledgedBossRecapUntilContinue` exceeded its 10 s timeout under full-suite load (5,862/5,863; passed 5/5 in isolation and in Release). In the second exact-candidate Release run (`e2ca5046468adba3d4613a7e7042ee92d90f01c9`), `Issue123PresentationGateTests.LeavingHomeWithAnOpenGate_NeverAcknowledgesIt_AndReentryAdvancesExactlyOnceWithoutRepeating` exceeded its 10 s `Step` timeout under full-suite load (5,862/5,863; passed 5/5 in isolation in 3 s and in Debug). Inspection of `ChromiumLayoutHarness.RunAsync` identified unthrottled parallel headless Chromium process launches across 9 test classes combined with synchronous `process.WaitForExit(...)` blocking .NET ThreadPool threads. `ChromiumLayoutHarness.RunAsync` was remediated to await `process.WaitForExitAsync(...)` under a `SemaphoreSlim(2, 2)` gate without changing production code or relaxing any test timeout or assertion.

**RED/GREEN**: running `Issue152SequentialCombatPresentationTests` against unmodified `main@84852f9993048cecd19144122639caa19cb35978` produced 8 behavioral assertion failures out of 9 executions (immediate `Recap` overlapping `boss-defeat` inside the card; immediate `.feedback-dialog` replacing `CyberDefenseHud` on incorrect, shield, timeout, and teaching attempts; immediate `SystemOverload` skipping fatal damage on `IsGameOver`; `SessionCheckIn` interrupting turn 20 in active combat; 2 boxed badge elements per HUD feedback state in Chromium) and 1 passing lifecycle guard; all 9 pass after the implementation. For Gate C F1/F2 remediation against `f8556123e4da940dc778c770e0ad152ec062b78e`, the 3 F1 suspended-operation regressions initially failed 3/3 on premature educational feedback rendering before `ShowCombatEffect`, and the F2 terminal summary assertion failed on missing `terminal-summary-metrics` in `SystemOverload`; all pass after the scoped remediation.

**Evidence boundaries**: controlled `TimeProvider` and delay clocks prove deterministic state ordering, not perceived motion pacing on hardware; headless Chromium on Windows is not Android System WebView; `130%` root font size approximates Android font scaling; accessible `aria-label` attributes are verified in DOM/CSS rather than TalkBack. No physical phone, Android emulator, APK packaging, or real learner data was used. Physical Android acceptance is `NOT_RUN` and requires a separate owner-authorized device retest.

## 52. Issue #145 Adaptive Cyber Defense Audio

- `AudioMvpSoundClipTests` checks deterministic PCM, distinct cues, safe endpoints and full shield and damage signatures in one composite. `Issue143CombatEffectTests` pins the revised durations while retaining the existing peak-level and expiry assertions.
- `AudioMvpPlaybackTests` renders 128 simulated seconds in fixed-size blocks, compares output from equivalent seeds, checks window variation, and verifies smooth sample boundaries, boss intensity, victory return, gain and ducking. A controlled output checks coexistence, per-lane invalidation, stale callbacks, serialized teardown and disposal during playback.
- The F1 regression toggles Music Off and On between renders with an independently active cue and an active or pending victory. A reference that observes Off verifies the reset entry envelope, exact PCM without stale victory, and the effect cursor. The test also checks rejection of a stale queue revision, bounded output and a fresh victory trigger.
- The F2 regressions exercise the shared ownership logic used by Android. They check the initial modes, both handoff directions, same-mode coexistence, consecutive changes, release ordering, denial and loss, late callbacks, and PCM continuity without cue or victory replay.
- `Issue152SequentialCombatPresentationTests` checks the committed normal-to-boss switch, a fresh victory during the existing boss effect, silence during recap and backgrounding, and the return to normal ambience after explicit Continue. Recovery retains the existing exactly-once presentation and playback assertions.
- `SoundPreferenceTests` exercises the production MAUI preference key through a synthetic store across all eight independent settings combinations and applicable reset paths. `SettingsAchievementsRenderingTests` checks default Off, grouped settings and explicit pressed states in English, German and Russian.

Focused RED results covered the incomplete composite, the missing Music control, and the absent evolving score, adaptive transition and mixed playback. In the Gate C remediation, two F1 PCM comparisons and five F2 owner-retirement assertions failed on the previous candidate. All eight corrected playback cases passed, including loss from the retiring owner during teardown. The tests use synthetic stores, fake visual clocks and controlled output. Native compilation establishes platform bindings. Physical listening, policy behavior on hardware, runtime routing and device acceptance are `NOT_RUN`. [Architecture and bounds](decisions/ADR-0015-adaptive-combat-audio.md)

### Issue #159 Android game audio eligibility

`AndroidGameAudioEligibilityTests` runs the production Android adapter and audio driver against synthetic platform services on the .NET test host. It checks startup with eligible normal, silent, vibrate and Do Not Disturb states. It exercises policy changes during focus acquisition and at track start, stream mute and zero volume, focus denial and loss (including transient loss and ducking), noisy-route cancellation, receiver teardown and rejection of requests from an interrupted lease. The neighboring audio, combat and preference tests cover lifecycle, independent settings and stale-cue prevention.

The host tests exercise the legacy focus path with synthetic callbacks. The Android target compiles the native bindings for both focus paths. The synthetic stream state tests application behavior when Android reports media mute. Actual system enforcement and audible output require physical tests with Do Not Disturb configured to allow and to suppress media. Physical listening and device acceptance for Issue #159 are `NOT_RUN`. [Issue #159](https://github.com/Tachiguro/MathFirst/issues/159)

## 53. Issue #157 Native apksigner Certificate-Output Compatibility

[Issue #157](https://github.com/Tachiguro/MathFirst/issues/157) restores compatibility between `AndroidApkValidator.VerifyApkSignatureAndExtractSigner` and Android build-tools `37.0.0` `apksigner` (reporting `apksigner version` `0.9`) without weakening cryptographic verification, single-signer enforcement, or development-debug signer classification.

- **Confirmed native root cause**: Read-only native diagnostics against an existing local debug-signed MathFirst Tester APK (`apksigner.bat verify --verbose --print-certs`) and bytecode inspection of `build-tools/37.0.0/lib/apksigner.jar` confirmed that build-tools `37.0.0` emits `V3.0 Signer: certificate DN:` / `V3.0 Signer: certificate SHA-256 digest:` (and `V2 Signer:` / `V1 Signer:` for v2/v1-only single signers) instead of build-tools `36.0.0`'s `Signer #1 certificate DN:` / `Signer #1 certificate SHA-256 digest:`. Process exit was `0` with `Verifies` and `Number of signers: 1`, so failure occurred strictly in the validator's hard-coded legacy DN regex.
- **Supported contract and fail-closed hardening**: `AndroidApkValidator` parses line-oriented output (LF and CRLF, harmless horizontal whitespace, benign `WARNING:` lines on either `stdout` or `stderr`), requires exit code `0`, no `DOES NOT VERIFY` or `ERROR:` diagnostic lines on either `stdout` or `stderr`, a standalone `Verifies` line, and exactly one `Number of signers: 1` line. It accepts strictly one unambiguous supported single-APK-signer prefix (`V3.0 Signer:`, `V2 Signer:`, `V1 Signer:`, or legacy `Signer #1`) consistently across signer attributes and requires a non-empty control-character-free subject DN and an exact 64-hexadecimal certificate SHA-256 digest bound to that same prefix. Scheme-prefixed labels (`V3.0 Signer:`, `V2 Signer:`, `V1 Signer:`) require corresponding positive `Verified using v<N> scheme` evidence and agreement with the highest verified supported base scheme (`v3` > `v2` > `v1`), while legacy numbered `Signer #1` output remains compatible both with valid scheme headers and without scheme headers. Scheme-header recognition uses horizontal-whitespace-consistent matching (`^Verified[ \t]+using\b`) so active unsupported `v3.1`/`v3.2` schemes and malformed, ambiguous, duplicate, or conflicting scheme headers are always rejected fail-closed. The validator excludes `Source Stamp Signer` / `Source Stamp Signer:`, public-key digests, and SHA-1/MD5 digests from APK signer proof, preserves the existing development-debug signer classification, and rejects v3.1 SDK-range rotation records, v3.2 hybrid PQC records, conflicting/duplicate records, cross-signer associations, and malformed or unanchored outputs. Production/distributable AAB validation (`AndroidAabValidator`) is unchanged.
- **RED/GREEN and neighbor regression evidence**:
  - Initial candidate (`main@06bc9a9580febb4c61a3f87b545f51bcdeac8a93` -> `4b9a25fb24981b7345adf29613378bcb1d78deba`): Adding synthetic build-tools `37.0.0` and security-hardening tests to `AndroidApkValidationTests` produced genuine behavioral RED (`25 failed, 101 passed, 0 skipped, 126 total`, exit code `1`), including `Validator_PassesOnNativeBuildTools37V30SignerOutput` failing with `apksigner verification failed: could not parse signer certificate distinguished name.`; after implementation and expansion (plus end-to-end Tester promotion coverage in `TesterApkWorkflowIntegrationTests`), focused `AndroidApkValidationTests` passed (`131 passed, 0 failed, 0 skipped`) and the ten-suite regression filter passed (`427 passed, 0 failed, 0 skipped`).
  - Gate C F1/F2 remediation (`4b9a25fb24981b7345adf29613378bcb1d78deba`): Adding synthetic behavioral regressions to `AndroidApkValidationTests` with production code unchanged (missing scheme headers and missing corresponding scheme evidence for scheme-prefixed labels, lower-scheme signer labels when a higher supported base scheme is verified, active `v3.1`/`v3.2` and malformed/conflicting scheme headers with horizontal-whitespace variations, `ERROR:` diagnostics on `stderr` and `stdout` across LF/CRLF/whitespace, plus benign warning, V1/V2/V3.0 native, and headerless legacy `Signer #1` controls) produced genuine behavioral RED (`37 failed, 144 passed, 0 skipped, 181 total`, exit code `1`). After implementing the bounded F1/F2 fixes in `AndroidApkValidator.cs`, focused `AndroidApkValidationTests` passed (`181 passed, 0 failed, 0 skipped`, exit code `0`) and the ten-suite release/packaging/signer/provenance/policy regression filter passed (`477 passed, 0 failed, 0 skipped`, exit code `0`).
- **Evidence boundaries**: Automated tests use synthetic APK archives, mocked tool runners, and isolated temporary directories. Native `apksigner` diagnostics used a read-only local APK without generating or altering signing keys. Actual Tester APK packaging, artifact promotion, device installation, native audio listening/runtime verification, production signing, and store actions are `NOT_RUN`. [APK validation gates](BUILD_AND_RELEASE.md#i-offline-local-apk-validation-scriptsvalidate-android-apkps1)

## 54. Issue #161 SQLite Fixture Isolation and Learner Initialization

Process-wide SQLite pool clearing in test teardown closed idle handles owned by unrelated fixtures. The nine calls were in the Unlock, Mastery Read, Proficiency Persona (suite cleanup and restart loop), Sector Recap, Home Presentation, UI Repairs, Synthetic Persona, and Rendered Upgrade Terminal paths. Fixtures dispose their own stores and retain their existing teardown order. Short-lived Sector Recap mutation, Home Presentation seed, and D10 Mastery seed connections use non-pooled leases. The Home Presentation regression holds a refresh open and verifies that the fixture waits for it before releasing its store and deleting the database. [Issue #161](https://github.com/Tachiguro/MathFirst/issues/161)

Fresh learner-store initialization had a separate connection leak. Saving the default progression through the public entry point recursively initialized the store and replaced the first connection reference. Initialization now persists defaults through a private helper bound to the connection it opened. The public save retains its initialization guard and shares the existing SQL and parameter binding. The store publishes readiness after schema work, default persistence, and index creation succeed. A failed initialization clears its connection pool and disposes its connection before propagating the original exception or cancellation. Schema version 9, starting store revision 1, default progression, migration order, transaction boundaries, production pooling, and test parallelization retain their existing contracts.

| Native Windows regression | RED | GREEN |
|---|---|---|
| Fixture isolation | The prior draft reported 9 failures against the original global clears. After removing the calls, 8 passed and Mastery retained its unrelated handle but failed to delete its own database. | All 9 passed. The cases verify unrelated idle handle identity and queryability, as well as fixture-owned file or directory release. |
| Learner initialization | With production source at the base, the fresh store retained its first handle after disposal and Windows prevented deletion. A rejected newer schema retained its handle when the exception returned. The current-schema control passed. Result was 1 passed, 2 failed, exit 1. | All 5 passed. The additional cases cover public save on a new database, repeated initialization, close and reopen, retry after schema rejection, and propagation of cancellation requested before open. |
| Affected and neighboring suites | Prior draft evidence included the Mastery deletion failure. | The combined Debug filter passed 423 with 0 failures and 0 skips, including Mastery Read (9), Issue #123 fixture isolation (2), and V8 migration (16). |

The fixture RED and partial GREEN counts come from the earlier native checkpoint. The new RED and GREEN runs above are draft evidence from synthetic temporary databases. The learner tests observe provider handles and exclusive Windows file access or directory deletion after normal teardown. No finalizer or process-wide pool clear is needed. The historical V7-to-V8 missing-column failure remains an unattributed intermittent failure. [Preserved checkpoint](https://github.com/Tachiguro/MathFirst/issues/161#issuecomment-7619417976)
