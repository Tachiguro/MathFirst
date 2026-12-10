# MathFirst Build and Release Governance

This document defines the lifecycle boundaries and invariant rules governing compilation, packaging, artifact signing, distribution, and release for MathFirst.

---

## 1. Lifecycle Boundary Taxonomy

To maintain safety and prevent premature assumptions, MathFirst strictly isolates the following ten distinct lifecycle stages. **No stage may be inferred from another.**

```
[1. Source Commit]
    └── [2. Source Merge]
            └── [3. Build]
                    └── [4. Package]
                            └── [5. Signing]
                                    └── [6. Upload]
                                            └── [7. Distribution]
                                                    └── [8. Installation]
                                                            └── [9. Manual Verification]
                                                                    └── [10. Production Release]
```

### Boundary Definitions
1. **Source Commit**: Recording verified changes on a local or remote Git branch. Does not imply integration into `main`.
2. **Source Merge**: Merging an approved PR into the default branch (`main`). Does not compile binaries or publish artifacts.
3. **Build**: Compiling source code, running type checks, and generating raw build outputs.
   - *Boundary Invariant*: Build does **not** prove behavioral correctness, does **not** imply automated test execution, does **not** assemble packages, and does **not** imply installation or release. Testing and Full Validation are distinct lifecycle gates.
4. **Package**: Assembling compiled outputs and assets into distributable formats (e.g. installers, archives, manifests). Does not imply binary signing or publication.
5. **Signing**: Cryptographically signing binaries or packages using official certificates.
6. **Upload**: Transferring signed artifacts to a staging or distribution repository.
7. **Distribution**: Making uploaded artifacts available across target distribution channels.
8. **Installation**: Deploying or installing artifacts into a target test or staging environment.
9. **Manual Verification**: Human validation of installed software on target hardware or environments.
10. **Production Release**: Declaring a specific package version officially available for general use.

---

## 2. Invariant Rules for Release Operations

1. **Signing and deployment approval**: Release signing, production deployments, Git tags and GitHub releases remain non-delegable and require separate affirmative owner approval. A mode name, source merge or central release-prep permission grants no signing authority. Existing external-secret and profile restrictions below remain binding.
2. **Store operations — OWNER_ONLY / NEVER_AUTOMATE**: Only the owner manually operates Google Play Console or any future store: binary uploads, store metadata, release creation/approval, tracks, rollouts and publication. Never automate via agents, APIs (including Play Developer Publishing API), CI publishing jobs, service accounts, Fastlane or browser/desktop input. No store credentials in repositories or on agent hosts. Owner approval cannot authorize an agent to perform these actions. Git push, PR, merge and local synchronization must have no publishing side effects.
3. **Traceability**: Every distributable artifact must be traceable to an exact immutable Git commit SHA on `main`.
4. **Local preparation only when authorized**: Build/package/offline validation steps require a bounded task; release signing additionally requires its separate approval. Stop before any store action. Give the owner a German manual checklist with verified commit/version/build, artifact name/SHA-256/signature status, risks, intended track and remaining manual steps. If the owner later reports a manual action, record it as owner-reported with store state not independently verified.
5. **Evidence and data safety**: Native Windows/Android compile and artifact validation do not prove installation, runtime behavior, device acceptance or release. Device/emulator/simulator/ADB and manual device testing need separate explicit authorization. Use synthetic fixtures and isolated temporary data; never inspect or test on real learner data. Data profile remains `UNCLASSIFIED`; future online features are undecided, and offline operation does not establish absence of personal data. Documentation changes grant no release authority and do not establish rollout acceptance.

## 3. MF-UX-003 Identity and Version Prerequisites

The canonical semantic release inputs are `ApplicationDisplayVersion` and `ApplicationVersion`, defined in `src/MathFirst.App/MathFirst.App.csproj`. Their current values are `1.0` and `1`. The stable application identifier is `com.tachiguro.mathfirst`.

MF-UX-003 provides the later packaging prerequisites: the MathFirst label, stable ApplicationId, canonical version/build inputs, final native app icon, adaptive icon, and splash identity. The package itself does not package, sign, upload, distribute, install, or publish an artifact.

---

## 4. Android Packaging Automation & Release Governance (MF-REL-001)

[ADR-0006](decisions/ADR-0006-android-packaging-signing-and-manifest-release-security.md) establishes the official packaging, signing, and release automation architecture for Android.

### A. Release Architecture & Tooling

The substantive release, packaging, signing policy, repository inspection, provenance generation, and validation logic is implemented in `tools/MathFirst.ReleaseTool`.

The repository provides thin PowerShell entry point wrappers:
- `scripts/package-android-aab.ps1`: orchestrates MSBuild property evaluation, `dotnet publish` for AAB bundles (`SourceCandidate`, `Distributable`), provenance emission, and atomic artifact promotion.
- `scripts/validate-android-aab.ps1`: invokes the offline AAB validator for structural, manifest, DEX bytecode, cryptographic signature, certificate chain, and provenance inspection.
- `scripts/package-android-tester-apk.ps1`: orchestrates MSBuild property evaluation, `dotnet publish` for standalone Tester APKs (`Tester` profile), provenance emission, and atomic artifact promotion.
- `scripts/validate-android-apk.ps1`: invokes the offline APK validator for structural, manifest, DEX bytecode, cryptographic signature (`apksigner`), certificate chain, and provenance inspection.

### B. Release Profiles & Diagnostics Compile Boundary

MathFirst release tooling and MSBuild configuration strictly isolate release profiles, build classifications, and tester diagnostics compile boundaries:

- **Build Property**: `MathFirstEnableTesterDiagnostics` controls whether tester diagnostics, clipboard/platform info, and telemetry export/share capabilities are compiled in.
  - Defaults to `true` under `Configuration == 'Debug'` and `false` under non-Debug / `Release` configurations.
  - Explicit caller overrides (e.g. `-p:MathFirstEnableTesterDiagnostics=true` or `false`) take precedence deterministically.
- **Compile Symbol**: `MATHFIRST_TESTER_DIAGNOSTICS` is defined if and only if `MathFirstEnableTesterDiagnostics == true`.
- **Component & DI Isolation**: When `MATHFIRST_TESTER_DIAGNOSTICS` is defined, `TesterDiagnosticsSection` renders diagnostic/export actions, and `MauiProgram.cs` registers conditional tester services (`IAppPlatformInfo`, `IClipboardService`, `ITelemetryJsonSerializer`, `ITelemetryShareService`, `TelemetryExportCoordinator`). When absent, `TesterDiagnosticsSection` compiles to an empty dependency-free stub rendering no UI, and tester-only DI registrations are omitted.
- **Shared Across All Profiles**: `AppBuildInfo`, `IInstallationIdStore`, `IInstallationIdProvider`, `ITelemetryShareCacheCleaner`, and `IAppResetCoordinator` remain registered in all profiles. `ITelemetryShareCacheCleaner` purges the `telemetry-share` cache directory on Full Local Reset across all build profiles (not Tester-only).

#### Release Profile & Compilation Matrix

| Profile | Configuration | Diagnostics Property | Compile Symbol (`MATHFIRST_TESTER_DIAGNOSTICS`) | Build Classification | Source Commit Semantics | Application ID | Package Format / Signing Posture | Distribution Status |
|---|---|---|---|---|---|---|---|---|
| **`Local` (Debug)** | `Debug` | `true` (default) | Defined | `Local` | Local working tree (or explicit) | `com.tachiguro.mathfirst` | Unpackaged / Debug local execution | Developer ergonomics |
| **`Local` (Release)** | `Release` | `false` (default) | Absent | `Local` | Local working tree (or explicit) | `com.tachiguro.mathfirst` | Unpackaged / Release local execution | Local validation |
| **`Tester`** | `Release` | `true` (explicit) | Defined | `Tester` | Authoritative Git `HEAD` | `com.tachiguro.mathfirst.tester` | APK / Development-debug signed (`-p:AndroidKeyStore=false`) | **Non-distributable** (tester distribution only) |
| **`SourceCandidate`** | `Release` | `false` (explicit) | Absent | `SourceCandidate` | Authoritative Git `HEAD` | `com.tachiguro.mathfirst` | AAB / Development-debug signed (`-p:AndroidKeyStore=false`) | **Non-distributable** (validation candidate) |
| **`Distributable`** | `Release` | `false` (explicit) | Absent | `Production` | Authoritative Git `HEAD` (on synchronized `main`) | `com.tachiguro.mathfirst` | AAB / Production release signed (`-p:AndroidKeyStore=true`) | **Distributable** (validated release candidate) |

### C. Android Platform Contract & Manifest Security

- **Target Framework**: `net11.0-android37.0` explicitly pins Android API 37 as the compile and target platform.
- **Minimum SDK**: `SupportedOSPlatformVersion` is pinned to `24.0` (Android 7.0 Nougat).
- **Application ID**:
  - `SourceCandidate` and `Distributable`: `com.tachiguro.mathfirst`.
  - `Tester`: `com.tachiguro.mathfirst.tester` (ensuring side-by-side coexistence with production installs).
- **Offline Invariant**: `src/MathFirst.App/Platforms/Android/AndroidManifest.xml` explicitly omits all network permissions (`android.permission.INTERNET`, `android.permission.ACCESS_NETWORK_STATE`). `BlazorWebView` assets are loaded locally from the packaged application.
  This describes the current platform contract, not a data-profile classification or a decision against future online features. Local learner storage and export/share flows still require evidence-based classification before a data-flow change.
- **Multi-Generation Backup Boundary**:
  - `android:allowBackup="true"` is enabled in `AndroidManifest.xml` to allow controlled device-to-device data migration.
  - **API 24–27** (`backup_rules.xml`): Full deny-all fallback (`<exclude domain="..." path="." />` across all 9 supported storage domains) because Android 7.0–8.1 cannot reliably isolate device transfer from cloud Auto Backup.
  - **API 28–30** (`xml-v28/backup_rules.xml`): Device-to-device transfer only (`requireFlags="deviceToDeviceTransfer"`) exclusively for the three approved learner SQLite files (`mathfirst_learner.db`, `mathfirst_learner.db-wal`, `mathfirst_learner.db-shm`).
  - **API 31+** (`xml/data_extraction_rules.xml`): Cloud backup is fully denied (`<cloud-backup>` excludes all domains); device transfer (`<device-transfer>`) allows only the three approved learner SQLite files.
  - *Transport Note*: Device-to-device migration depends on Android OS and OEM transport capabilities; migration cannot be guaranteed by configuration alone.

### D. Signing Secret Handling

- **No Plaintext Passwords**: Passwords and secret values are never passed on the command line or printed to logs.
- **File Indirection**: The canonical `Distributable` packaging path uses .NET Android file indirection:
  ```
  -p:AndroidSigningStorePass=file:<path-to-store-password-file>
  -p:AndroidSigningKeyPass=file:<path-to-key-password-file>
  ```
- **External Secret Isolation**: Keystores and password files must reside outside the repository root and outside `artifacts/`. The tool verifies absolute paths and rejects secret paths that traverse filesystem reparse points.
- **Tester and SourceCandidate Signing**: Explicitly disable production keystores (`-p:AndroidKeyStore=false`) and rely exclusively on the local development/debug keystore. Release signing options are rejected when targeting `Tester` or `SourceCandidate`.
- **Repository Hygiene**: `.gitignore` strictly ignores keystores (`*.keystore`, `*.jks`, `*.p12`, `*.pfx`), secret files (`signing.properties`, `.env`), and release output directories (`artifacts/`, `*.aab`, `*.apk`).
- *Secret Risk Baseline*: While file indirection eliminates plaintext CLI exposure, operators remain responsible for external key storage and credential lifecycle management.

### E. Mandatory Provenance Schema v1

Every packaged artifact is accompanied by a `<ArtifactId>.provenance.json` metadata record (Schema Version 1) capturing:
- **Artifact**: File name, classification (`source-candidate-debug-signed`, `distributable-release-signed-pending-validation`, or `tester-debug-signed`), size in bytes, and lowercase SHA-256 hash.
- **Application**: Application ID (`com.tachiguro.mathfirst` for AAB profiles, `com.tachiguro.mathfirst.tester` for Tester APK), display version, and build number.
- **Source**: Expected commit SHA, actual `HEAD` commit SHA, branch ref, source classification, and clean working tree status.
- **Build**: Configuration (`Release`), target framework (`net11.0-android37.0`), minimum SDK (`24.0`), target SDK (`37.0`), requested version overrides, and tool versions (`dotnetSdk`, `msbuild`, `androidNetSdk`).
- **Signing**: Signing state (`development-debug` or `release-expected-pending-validation`), expected certificate fingerprint, and validated certificate fingerprint.
- **Timestamp**: Exact UTC generation timestamp (`generatedAtUtc`).

*Provenance Integrity*: Provenance JSON serves as structured evidence metadata, not cryptographic proof or self-attestation. The offline validator independently recomputes the artifact SHA-256 and verifies all properties against the bundle/package bytes. Packaging serializes the staged provenance exactly once; validation, the validation receipt, and `SHA256SUMS` bind those immutable staged file bytes without rewriting the provenance afterward.

### F. AAB Packaging Automation (`scripts/package-android-aab.ps1`)

**Syntax**:
```powershell
pwsh -File scripts/package-android-aab.ps1 `
    -Profile <SourceCandidate|Distributable> `
    -ExpectedCommitSha <40-character-git-sha> `
    [-DisplayVersion <version-override>] `
    [-BuildNumber <build-number-override>] `
    [-KeystorePath <path-to-external-keystore>] `
    [-KeyAlias <key-alias>] `
    [-StorePasswordFile <path-to-store-pass-file>] `
    [-KeyPasswordFile <path-to-key-pass-file>] `
    [-ExpectedSignerCertificateSha256 <64-hex-fingerprint>]
```

**Example (SourceCandidate)**:
```powershell
pwsh -File scripts/package-android-aab.ps1 `
    -Profile SourceCandidate `
    -ExpectedCommitSha <EXACT_HEAD_SHA>
```

**Deterministic Output Format**:
`MathFirst-v{DisplayVersion}-b{BuildNumber}-{ShortCommit}-{Classification}.aab`

### G. Offline Local AAB Validation (`scripts/validate-android-aab.ps1`)

**Syntax**:
```powershell
pwsh -File scripts/validate-android-aab.ps1 `
    -AabPath <path-to-aab> `
    -ProvenancePath <path-to-provenance-json> `
    -ExpectedCommitSha <40-character-git-sha> `
    -Profile <SourceCandidate|Distributable> `
    [-ExpectedDisplayVersion <version>] `
    [-ExpectedBuildNumber <build>] `
    [-ExpectedSignerCertificateSha256 <64-hex-fingerprint>] `
    [-RepositoryRoot <path-to-repo-root>]
```

**Authoritative AAB Validation Gates**:
1. **Path & Extension**: Asserts `.aab` and `.provenance.json` exist and are non-empty; verifies 40-character hexadecimal commit SHA.
2. **Provenance Conformance**: Verifies Schema Version 1, recomputes artifact SHA-256, verifies exact byte size, and matches application/build/source fields.
3. **Bundletool Structural Validation**: Executes `bundletool validate --bundle=<aab>`.
4. **Binary Manifest Inspection**: Executes `bundletool dump manifest --bundle=<aab>` and asserts:
   - `package == "com.tachiguro.mathfirst"`
   - `versionCode` and `versionName` match provenance
   - `minSdkVersion == "24"` and `targetSdkVersion == "37"`
   - `android:debuggable != "true"` (omitted or false in Release)
   - Zero network permissions (absence of `INTERNET` and `ACCESS_NETWORK_STATE`)
   - Backup wiring: `android:allowBackup="true"`, `android:fullBackupContent="@xml/backup_rules"`, `android:dataExtractionRules="@xml/data_extraction_rules"`
5. **Resource Verification**: Runs `bundletool dump resources` and inspects archive zip entries for `backup_rules.xml`, `xml-v28/backup_rules.xml`, and `data_extraction_rules.xml`.
6. **DEX Bytecode Validation**: Extracts `.dex` entries from `base/dex/` into an isolated temporary directory and executes `dexdump -f` on each DEX payload.
7. **Cryptographic Signature Verification**: Runs `jarsigner -verify <aab>`. Standard Android self-signed certificate, trust-path, and timestamp warnings are accepted as non-fatal warnings; unsigned bundles or cryptographic signature failures fail validation.
8. **Signer Certificate Extraction & Policy**: Invokes `keytool -printcert -jarfile <aab> -rfc` to extract X.509 certificates:
   - Enforces the V1 exactly-one-independent-signer policy.
   - Extracts the leaf certificate SHA-256 fingerprint when certificate chains are present.
   - `SourceCandidate`: Accepts Android Debug certificate (classification: `development-debug`, non-distributable).
   - `Distributable`: Rejects Android Debug signers, verifies the certificate is within its valid date range (`NotBefore`..`NotAfter`), matches the 64-hexadecimal `ExpectedSignerCertificateSha256` fingerprint, and approves classification `release-distributable`.

### H. Tester APK Packaging Automation (`scripts/package-android-tester-apk.ps1`)

**Syntax**:
```powershell
pwsh -File scripts/package-android-tester-apk.ps1 `
    -ExpectedCommitSha <40-character-git-sha> `
    [-DisplayVersion <version-override>] `
    [-BuildNumber <build-number-override>]
```

**Deterministic Output Format**:
`MathFirst-Tester-v{DisplayVersion}-b{BuildNumber}-{ShortCommit}-tester.apk`

**Deterministic Destination Hierarchy**:
`artifacts/android/tester/<ArtifactId>/`

### I. Offline Local APK Validation (`scripts/validate-android-apk.ps1`)

**Syntax**:
```powershell
pwsh -File scripts/validate-android-apk.ps1 `
    -ApkPath <path-to-apk> `
    -ProvenancePath <path-to-provenance-json> `
    -ExpectedCommitSha <40-character-git-sha> `
    [-ExpectedDisplayVersion <version>] `
    [-ExpectedBuildNumber <build>] `
    [-ExpectedSignerCertificateSha256 <64-hex-fingerprint>] `
    [-RepositoryRoot <path-to-repo-root>]
```

**Authoritative APK Validation Gates (`AndroidApkValidator`)**:
1. **Path & Extension**: Asserts `.apk` and `.provenance.json` exist and are non-empty; verifies 40-character hexadecimal commit SHA.
2. **Provenance Conformance**: Verifies Schema Version 1, recomputes artifact SHA-256, verifies exact byte size, matches `com.tachiguro.mathfirst.tester` application ID, `tester-debug-signed` classification, and build/source fields.
3. **APK Signature & Certificate Verification (`apksigner`)**: Executes `apksigner verify --verbose --print-certs <apk>` (strictly rejecting `jarsigner` for APK verification). Requires exit code `0`, standalone `Verifies` marker without `DOES NOT VERIFY` or `ERROR:` diagnostic lines on either `stdout` or `stderr` (preserving benign `WARNING:` lines across LF/CRLF and horizontal whitespace), and `Number of signers: 1`. Parses certificate subject DN and exact 64-hexadecimal certificate SHA-256 digest strictly from one unambiguous supported single-APK-signer prefix — Android build-tools 37.0.0 scheme-prefixed labels (`V3.0 Signer:`, `V2 Signer:`, `V1 Signer:`) or legacy numbered `Signer #1` — requiring consistent prefix association across signer attributes. For scheme-prefixed labels, requires corresponding positive `Verified using v<N> scheme` verification evidence and agreement with the highest verified supported base signature scheme (`v3` > `v2` > `v1`); legacy numbered `Signer #1` output remains supported both with valid scheme headers and without scheme headers. Recognizes and validates `Verified using ...` scheme headers consistently with the horizontal-whitespace contract, failing closed on active unsupported `v3.1` / `v3.2` schemes, malformed/ambiguous/duplicate/conflicting scheme headers, multi-record SDK-range (`v3.1`) or hybrid (`v3.2`) signer outputs, conflicting/cross-signer records, or unanchored digests. Explicitly excludes `Source Stamp Signer` / `Source Stamp Signer:`, public-key digests, and SHA-1/MD5 digests from APK signer identity, and enforces existing development-debug signer classification.
4. **Binary Manifest Inspection (`aapt2 dump xmltree`)**: Executes `aapt2 dump xmltree <apk> --file AndroidManifest.xml` and asserts:
   - `package == "com.tachiguro.mathfirst.tester"`
   - `versionCode` and `versionName` match provenance
   - `minSdkVersion == "24"` and `targetSdkVersion == "37"`
   - `android:debuggable != "true"` (omitted or false in Release)
   - Zero network permissions (strict absence of `android.permission.INTERNET` and `android.permission.ACCESS_NETWORK_STATE`)
   - Backup wiring: `android:allowBackup="true"`, `android:fullBackupContent="@xml/backup_rules"`, `android:dataExtractionRules="@xml/data_extraction_rules"`
5. **Archive Resource Inspection**: Inspects APK zip entries for `res/xml/backup_rules.xml`, `res/xml-v28/backup_rules.xml`, and `res/xml/data_extraction_rules.xml` (or compiled resource table equivalents).
6. **DEX Bytecode Validation**: Extracts `.dex` entries (`classes.dex`, `classes2.dex`, etc.) from the APK into an isolated temporary directory and executes `dexdump -f` on each DEX payload.

### J. Artifact Workspace & Promotion

- **Fixed Destination Hierarchy**: `artifacts/android/source-candidate/<ArtifactId>/`, `artifacts/android/distributable/<ArtifactId>/`, and `artifacts/android/tester/<ArtifactId>/`.
- **Stable Artifact Identity**:
  - AAB: `MathFirst-v{DisplayVersion}-b{BuildNumber}-{ShortCommit}-{Classification}.aab`
  - Tester APK: `MathFirst-Tester-v{DisplayVersion}-b{BuildNumber}-{ShortCommit}-tester.apk`
- **Isolated Staging**: Packaging occurs in an invocation-unique directory under `artifacts/android/.staging/<InvocationGuid>/`.
- **Single-Artifact Selection**: Selects exactly one `.aab` or `.apk` produced in the publish output; rejects ambiguous multiple outputs.
- **No Overwrite / Force Path**: Aborts if the destination directory already exists.
- **Exact Evidence Directory**: A successful promotion contains exactly `<ArtifactId>.<ext>`, `<ArtifactId>.provenance.json`, `<ArtifactId>.validation.json`, `TESTER_README.md`, and `SHA256SUMS`; unsigned publish intermediates are never promoted.
- **Validation-Gated Promotion**: The exact staged artifact and provenance are validated before promotion. All profiles require `ValidatorApproved`; the result must agree with the requested profile and exact staged artifact hash.
- **Atomic Move & Cleanup**: Staged artifacts are promoted via an atomic directory move (`Directory.Move`), followed by invocation staging directory deletion.

### K. Validation Receipt and Tester Evidence

`<ArtifactId>.validation.json` is ValidationReceipt Schema v1. It uses stable string values for `profile` (`SourceCandidate`, `Distributable`, or `Tester`) and `status` (`ValidatorApproved`) and contains:

- `schemaVersion`, `generatedAtUtc`, `profile`, `status`, and `isDistributable`;
- `artifact.fileName` and `artifact.sha256` for the exact staged artifact bytes;
- `provenance.fileName` and `provenance.sha256` for the exact serialized staged provenance bytes; and
- `signer.certificateSha256` and `signer.classification` (`development-debug` or `release-distributable`).

The schema intentionally has no `checks` property. `SourceCandidate` and `Tester` receipts are non-distributable and development/debug signed (`isDistributable: false`); `Distributable` receipts are distributable only after release-signer validation (`isDistributable: true`).

`TESTER_README.md` identifies the artifact and evidence files and states the tester boundaries:
- For AAB: an AAB is not directly installable; conversion, installation, Play upload, and manual device verification remain separate activities.
- For Tester APK: the APK is an installable tester artifact signed with local development/debug credentials, uses `com.tachiguro.mathfirst.tester` to coexist safely alongside production installs, and does not share or migrate production app data.

`SHA256SUMS` contains exactly four ordinally sorted entries for the artifact (AAB or APK), provenance JSON, validation JSON, and tester README. It excludes itself, uses lowercase SHA-256 values, an exact two-space delimiter, LF line endings, and one final LF. Hashes are computed from the final staged file bytes immediately before promotion.

### L. Signing, Update, and Coexistence Boundaries

1. **Development/Debug Signer Invariant**: Tester APKs and SourceCandidate AABs are signed with local development/debug keystores (`~/.android/debug.keystore`). Debug keystores are generated per developer machine and are not shared.
2. **Android In-Place Update Requirement**: Android requires that any in-place application update (`adb install -r` or sideload update) be signed with the exact same cryptographic certificate. Tester APKs built on different developer machines will fail in-place installation over each other without first uninstalling the prior build.
3. **Application Coexistence**: Tester APKs use application ID `com.tachiguro.mathfirst.tester`, ensuring they install and execute in an isolated Android sandbox completely separate from the production application (`com.tachiguro.mathfirst`). They can be installed simultaneously on the same device without conflict.
4. **Data Isolation**: No automatic data migration exists between `com.tachiguro.mathfirst` and `com.tachiguro.mathfirst.tester`. Each maintains its own isolated SQLite learner database.

### M. Release Boundary Invariants

1. **Packaging is Not Distribution**: Generating a `SourceCandidate`, `Distributable`, or `Tester` package does not publish the application.
2. **Synchronized Main for Distributable**: `Distributable` packages cannot be built from feature branches.
3. **Google Play / Other Stores**: Uploads, metadata, releases, tracks, rollouts and publication are **OWNER_ONLY / NEVER_AUTOMATE** (§2). No task or approval delegates them to an agent.
4. **Device Testing**: Local offline validation does not replace real-device installation testing.
5. **Evidence Is Not Delivery**: The five-file evidence directory does not imply upload, distribution, installation, manual verification, or release publication.
