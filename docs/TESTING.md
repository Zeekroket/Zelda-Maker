# Automated testing and CI — WP-09

Scope: current minimal WPF product foundation, not a functional ROM editor. See [issue #21](https://github.com/Zeekroket/Zelda-Maker/issues/21) and [coverage obligation #14](https://github.com/Zeekroket/Zelda-Maker/issues/14).

Run `./scripts/test.ps1` from a clean Windows checkout with Git and the pinned SDK in global.json. The harness calls the existing unsigned build, checks the exact clean commit, SDK, package graph, build steps, actual unsigned apphost, candidate file sizes and SHA-256 manifest, invalid application argument, signing-argument rejection, dirty-source rejection in an isolated clone and clean original checkout. Rejection tests are deliberately stopped before certificate access. A unique evidence directory retains the build and test JSON and logs, including failures. No installation, signing, protected input, release or binary distribution. Do not treat manifest rehashing as repeat-build binary equality.

CI uses Windows hosted runners, read-only repository permissions, exact PR head (or main push commit), official checkout and setup-dotnet actions pinned to the reviewed v4 commit references, and the same product-owned test entry point. Checkout credentials are not persisted. No signing secrets or artifact uploads. WP-10 extends CI with unsigned installer/portable packaging and isolated lifecycle tests; ordinary product regression remains unsigned. Hosted SDK setup is separate from the maintainer's machine. Record exact-head actual run and failures; no acceptance on workflow creation alone. Updating action or SDK pins requires review.

## Evidence expansion as features are implemented

| Layer | Required future regression evidence |
| --- | --- |
| Editor core | Synthetic logical commands, footprints, invalid operations, atomic undo/redo and project state |
| Game Boy adapter | Bounded synthetic parser and malformed-input tests in CI; exact supported local ROM identity, no-op, deterministic native build, IPS round-trip and preservation on authorized local inputs |
| Rendering | Pixel-exact synthetic decoder, integer scale/alpha and DPI tests; authentic contextual graphics against fresh exact-build emulator references locally |
| UX | Keyboard and equivalent actions, focus and UI Automation/Narrator, contrast/scaling, actual Windows DPI transitions |
| Storage/recovery | Path identity, aliases, concurrency, malformed schema, failure/interruption, last good artifact and restart/retry |
| Gameplay | Local SameBoy and original hardware milestone tests; full category coverage remains #14 |
| Distribution | Actual signed candidate, installer/portable payload, dependency provenance, runtime and upgrade tests under WP-10 |

Separate development, functional, acceptance and release evidence. No protected fixtures or private reports in public Git or hosted CI. Product-owned tests are intended for the existing M8-Dev runner; see [integration contract](M8-DEV.md). Actual runner integration validation is WP-11. Current tests cannot pass unimplemented features or all QG-01 through QG-09 gates.

The actual WP-07 signed shell passed on the maintainer machine at head `bf755ddc92cf5610e9241f4e77491e8aa10f69c5`; PR #20 merged with identical tree at `5353ad1df4843b5e96fbbebe843a042f214037f1`. This is separate from the unsigned WP-09 run.

## R01-WP-01 — Editor core regression candidate

The existing unsigned regression entry point additionally restores and runs the package-free net10.0 console regression from the owned exact-commit build source, recording the log and named results in the existing report. It exercises independent assembly boundaries, typed identities, immutable snapshot ownership, placement/replace/move/remove, multi-record atomicity, undo/redo, navigation and stale/invalid/no-op rejection. The WPF apphost smoke test loads both first-party libraries; package allowlists include them and existing lifecycle tests remain required. These synthetic tests do not establish native placement, collision, parsing, rendering, persistence or gameplay. Exact-head CI and local M8-Dev evidence are pending until actually run.
