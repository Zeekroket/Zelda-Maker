# M8-Dev integration — WP-11

Date: 2026-12-06. Candidate under [issue #25](https://github.com/Zeekroket/Zelda-Maker/issues/25). Follow the accepted [M8 development standards](https://github.com/Zeekroket/M8/blob/main/docs/STANDARDS.md). The ecosystem repository remains documentation-only. The runner is a separate, local, version-controlled PowerShell tool; do not introduce a hosted runner repository or a shared application runtime.

## Product-owned contract

| Purpose | Existing entry point | Evidence |
| --- | --- | --- |
| Unsigned regression | `scripts/test.ps1 -EvidenceRoot <owned absolute path>` | `WP09-<run>/test-result.json`, nested build report, logs and hashes |
| Unsigned development build only | `scripts/build.ps1 -EvidenceRoot <owned absolute path>` | `WP07-<run>/build-result.json` |
| Separate packaging verification | `scripts/package.ps1` or `scripts/build-installer.ps1` | WP-10 package report and artifacts; explicit compiler, signing and installation choices as applicable |

The regression entry point already builds and smoke-tests the application. Do not run a separate build before regression unless the scope specifically requires it. Normal runner regression is unsigned and does not install, package, sign or publish. It uses no game content. The exact SDK and Windows prerequisites are in global.json and the existing product scripts.

Both build and test require a clean Git checkout; the build exports the exact tracked commit to its own unique source directory. The test also creates a disposable dirty-checkout fixture. Therefore a plain source export without Git metadata cannot be substituted for an isolated checkout. The runner must preserve the exact commit and Git metadata when providing the Zelda Maker source; never weaken product guards to make an export pass. Do not modify the user's working checkout. Dirty-source development support is not provided by the current product scripts.

## Runner integration and evidence

Use the existing local M8-Dev workspace, its version-controlled tools and product-specific scripts, fixtures, runs, reports and archive directories. Route Zelda Maker to its product-owned test entry point, with the evidence root within the owned run directory. Keep source and evidence separate. Retain the runner identity/version, run ID and timestamps, product, mode, issue/roadmap/WP/PR, exact commit and branch, clean state, source digest, SDK, commands, durations, test counts, exit codes, integrity, cleanup and errors.

Read the actual product report rather than relying only on console text or a successful process exit. Distinguish the nested build steps from regression assertions. The current report records three rejection exit checks separately from the eighteen named console regression checks; preserve that distinction when calculating counts. Missing or partial reports must not be relabeled as passing. Persist necessary reports and logs before cleaning successful owned runs; preserve failed runs. Keep CI, manual, functional and release evidence distinct. No private evidence, local paths, protected game data, credentials or binaries in public source.

## Current state and validation plan

Product scripts have already passed WP-09 and WP-10 Windows CI and the relevant signed local qualification. This does not establish M8-Dev compatibility. The actual current local runner source, routing, isolation mechanism and self-tests have not been inspected. Inspect that revision before choosing the minimal runner change, then run its self-tests and an actual exact-clean-commit Zelda Maker regression. Do not modify other product routes without a concrete reason. The local runner change belongs in its own local repository; the product PR records the contract and observed evidence only. WP-11 remains open; no acceptance or release inferred.
