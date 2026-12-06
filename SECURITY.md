# Local storage, security and recovery contract — WP-08

Date: 2026-12-06. WP-08 design accepted; no full persistence implementation or release acceptance. See [issue #18](https://github.com/Zeekroket/Zelda-Maker/issues/18), [product scope](docs/PRODUCT.md), [architecture](docs/ARCHITECTURE.md) and [release policy](RELEASE.md). The central M8 storage and trust standards are direction/draft documents; the actionable product contract below does not assert ecosystem compliance.

## Storage and ownership

Use one product-owned path resolver. Installed state defaults to `%LOCALAPPDATA%\Zeekroket\Zelda-Maker`; portable state uses an explicitly selected portable mode rooted at its own distribution directory. An explicit package mode marker is a WP-10 candidate; no silent switching based on path writability. If the selected state root is unavailable, show an actionable error. Do not silently use another installation's state or create it in the current working directory.

| Data | Ownership / intended path |
| --- | --- |
| Distribution | Installed application directory or portable root; binaries, notices and integrity manifest; immutable during ordinary use |
| Settings | State root `data/settings.json`; minimal local UI preferences, recent project references, explicitly configured external emulator |
| Rebuildable data | State root `cache/`; revision-keyed metadata, never authoritative project edits |
| Diagnostics | State root `logs/`; local and minimized, no ROM contents, dialogue, private keys or full paths in shareable reports |
| Recovery | State root `data/recovery/`; owned pending transaction/backup records, not disposable cache |
| Project | User-selected location; versioned project document and local edit records; separate from ROM and application directories |
| Original ROM | User-selected read-only source; exact supported profile and measured identity, never implicit copy or write |
| Output | User-selected destination; stage in a destination-owned temporary file, distinct from source and project |
| External emulator | User-configured local executable, outside distribution initially; no implicit install, download, update or signing |

Create categories only as needed. Do not move or delete the previous Zelda-GB installation, projects, save states, emulator, or M8-Dev evidence. Installed and portable copies do not silently share settings or recovery records. Uninstallation/portable removal behavior requires explicit WP-10 review. User-owned projects and exports are not removed automatically.

Use versioned JSON for small settings and project edit records, not SQLite or a shared database until measured volume/concurrency requires reconsideration. Record schema version independently of ROM profile, stable project ID, exact source identity, logical edit identities and source-relative references. Local paths are locators, not identity. When a ROM moves, request a new path and verify identity; never substitute a different revision. Future schemas must fail safely on unsupported versions and must not overwrite unreadable/newer documents. Migration needs separate approval, backup and repeatable recovery evidence. Ordinary local JSON is not encrypted.

## Trust boundaries and threats

| Boundary / risk | Required control |
| --- | --- |
| Malformed ROM or project | Read-only open, exact supported revision, bounded lengths/counts/pointers/offset arithmetic, strict schema and domain validation, reject unknown executable payloads; do not deserialize arbitrary types |
| Imported archives (if implemented) | Bound expansion and file counts; reject traversal, absolute paths and unsafe links; extract only into isolated owned staging; no executable imports; archive import is not required for initial project opening |
| Source or unrelated-file overwrite | Canonical path and file identity checks, reject output aliasing source/project/distribution; account for Windows case, junctions, hard links and reparse points; verify before commit and preserve originals |
| Concurrent writers / stale state | Coordinate writers using owned exclusive handles or equivalent; detect changed baseline before replace; do not infer active process from existence of lock filename; never remove another writer's lock |
| Interruption / permissions / full disk | Stage on destination volume, flush and verify before atomic replace where supported; preserve previous valid file, report failure and retain owned recovery evidence; do not delete recovery artifacts implicitly |
| External emulator | Explicit local executable selection, verify file identity and provenance when qualifying; use argument list without shell interpolation, no elevated execution or implicit download. A configured executable is not a security sandbox |
| Dependencies and build | Official sources, resolved graph, actual artifact hashes and applicable signature checks; fail closed on mismatches; no automatic signing, update or trust-store mutation |
| Diagnostic disclosure | Local by default, minimal retained fields, redact absolute paths and identifiers when sharing; no source content, credentials, private signing keys, hidden telemetry or uploads |
| Unsupported project or revision | Keep current valid view and on-disk files unchanged; explain what failed and how to select a compatible source; do not infer compatibility or silently downgrade |

## Transaction and recovery rules

Project save and ROM output are separate transactions. Read the immutable source, validate the intended edit snapshot, stage the full candidate beside the intended output, flush/close, reopen and validate, then commit with a supported atomic replacement mechanism. For a first write, create without overwriting an unexpected destination. For replacement, retain the previous good file or a verified recoverable backup; if atomic replacement cannot be established, fail safely rather than copy over live data. Filesystem, permissions, reparse-point and race behavior must be tested on Windows; the contract does not claim that a path string comparison alone prevents aliases or races.

Cancellation before commit must preserve previous output; after commit, report what was committed rather than claim cancellation rolled it back. A successful build followed by emulator failure remains a verified output with a separate launch failure. Recovery startup recognizes only product-owned records with validated identity, verifies candidate and prior artifact, and lets the user retry, restore or keep the current valid file. No automatic legacy migration, unbounded retry, silent reset, overwrite of conflicting edits or cleanup of unrelated files. Track actual operation phase and errors; a failed write must not mark a project clean.

## Dependency inventory — stage boundary

At WP-08 design preparation no product executable or resolved product package graph existed. WP-07/09/10 subsequently qualified the local WPF shell, zero NuGet package libraries, and local signed development packaging; see [foundation acceptance](docs/FOUNDATION-ACCEPTANCE.md). The following inventory preserves the original design-stage evidence and outstanding release qualification. WP-03 local evidence establishes SDK/runtime availability and a signed disposable spike, not production dependency qualification. See [architecture evidence](docs/ARCHITECTURE.md).

| Component | Role and current evidence | Outstanding evidence |
| --- | --- | --- |
| .NET SDK 10.0.404 | Build; observed in maintainer console. Official Microsoft distribution intended; actual installer/source/digest unknown | Resolve exact SDK, source and artifact provenance in WP-07 |
| .NET / Windows Desktop Runtime 10.0.15 | Observed installed; framework-dependent candidate; MIT source plus artifact-specific Windows terms | Actual product restore graph, installed runtime origin/digest and applicable licenses/notices, current advisory review |
| WPF apphost and first-party assemblies | Not built as product yet; candidate framework-dependent app | Exact commit, output inventory, measured hashes, signature and execution evidence |
| SameBoy v1.0.5 | Existing locally configured emulator reference; Expat license observed in snapshot; not bundled | Actual selected executable identity, source/hash, bundled component licenses and security review; no distribution approval |
| DigiCert timestamp | Explicit signing-time external request; observed successful WP-03 timestamp | Record actual signer/timestamp chain and verification on product build; no mandatory application network |
| Additional packages | None declared in the two disposable spikes; no product graph yet | Verify resolved/transitive/native/test dependencies and notices at exact product head |
| Research references | LADXR and LADX-Disassembly consulted; no code/assets adopted | Review provenance/rights before any reuse; not a runtime dependency |

For each actual component record declared, resolved and deployed identity separately, acquisition/source URL, artifact/platform, expected and measured SHA-256, authenticity trust basis, license/notice obligations, distribution role, advisory date/findings, patch owner and recovery procedure. Unknown is explicit. Check official advisories and artifact-specific terms on dependency changes and before release. Do not claim vulnerability-free status from the inventory. No runtime bundle, emulator redistribution or application license is approved by this design.

## Verification matrix

| Scenario | Expected result | Current evidence |
| --- | --- | --- |
| Installed/portable path isolation, unavailable root, moved ROM | Independent state, clear failure, exact identity revalidation | NOT RUN — product resolver absent |
| Malformed/oversized project and ROM, invalid pointers, unsupported version | Bounded rejection; unchanged source and current project | WP-03 representative ROM rejection only; product tests NOT RUN |
| Source alias, link, path traversal, concurrent modification | Reject conflicting operation; preserve original and unrelated files | NOT RUN |
| Disk full, permission denied, process interruption, cancellation before/after commit | Last good output preserved; recoverable evidence and accurate state | NOT RUN |
| Multiple instances, stale locks, restart/retry | No silent overwrite, loss or duplicated transaction | NOT RUN |
| Project round-trip, newer schema and migration/downgrade | Deterministic supported round-trip; reject unsupported migration safely | NOT RUN |
| Valid build plus failed emulator start | Verified output retained; separate retryable launch error | NOT RUN |
| Missing/mismatched dependency, signature, advisory | Fail closed where required; record actual source, digest, trust and decision | WP-03 local signing evidence only; product tests NOT RUN |
| Uninstall/upgrade/portable removal and backups | Explicit user control, data preservation, documented limitations | NOT RUN — WP-10 |

WP-08 design acceptance does not pass QG-02/03/04/06/07/09. WP-07, WP-09, WP-10 and WP-11 must connect actual implementation, artifact evidence, failure tests and isolated runner records. Maintain a private vulnerability reporting route by requesting a private contact channel without posting sensitive data publicly. No release, migration or distribution decision is made here.

Current product-wide qualification is tracked in [#28](https://github.com/Zeekroket/Zelda-Maker/issues/28). WP-10 verified storage-mode resolution and installer rejection/preservation within the shell scope; actual project persistence and failure/recovery tests remain outstanding.
