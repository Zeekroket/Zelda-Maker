# Architecture decision candidate — WP-03

Status: proposed, not accepted. 2026-12-05.

Goal: a responsive visual game-building application with a reliable native ROM pipeline, maintainable by one developer, and a signed Windows build. Existing requirements do not mandate Python, C#, WPF, or an embedded emulator. Compare the simplest viable routes before implementation.

| Option | User impact | Effort / maintenance | Security, distribution, preservation and verification |
| --- | --- | --- | --- |
| A: Continue Tkinter | Retains current workflows; requires substantial UI redesign | Smallest port effort, but old UI/data coupling remains | Python packaging/signing and dependency review needed; legacy tests reusable |
| B: C#/.NET 10 + WPF | Native Windows shell, custom pixel canvas, familiar M8 build conventions | Porting ROM logic and testing rendering required; single application language | Framework-dependent runtime candidate, signing via Windows store, explicit dependency review, no ROM migration by default |
| C: WPF + Python worker | Allows retaining current ROM implementation while replacing UI | Two runtime stacks, IPC, deployment and failure boundaries | More provenance/runtime/transaction checks, compatibility must be tested |

Recommendation: investigate B first, using A as benchmark and behavioral reference. Do not retain a second runtime unless evidence shows a clear benefit. No new game engine or embedded emulator for the initial milestone. Keep the existing external SameBoy integration as the simplest viable approach. Avoid premature abstraction for SNES; define platform-independent editor commands and keep hardware-specific parsing/writing inside the Game Boy adapter.

## Candidate boundaries

- Desktop UI: canvas, palette, tools, accessible keyboard interactions.
- Core: typed room/asset identity, reversible editor commands, project state and validation; no UI dependency.
- Game Boy adapter: verified ROM identity, records, graphics, engine constraints, deterministic build and IPS.
- Local services: project/output paths, external emulator launch, staged writes and diagnostics.
- Tests: synthetic fixtures first, authorized ROM locally for round-trip and reference comparisons.

## Verification spike before adoption

1. Windows .NET SDK/runtime availability and license/distribution review of actual artifacts.
2. Pixel-exact nearest-neighbor rendering of a 160×128 room at integer scales; alpha composition, sprite overlays, pointer-to-grid, DPI and keyboard focus.
3. Single-command placement/replacement/drag with atomic undo and an independently tested core.
4. Reproduce the legacy no-op ROM and one known edit without altering source; validate IPS round-trip and repeatable output.
5. Build the Windows executable; exercise explicit signing and verify certificate trust on the maintainer's machine.

Blocked here: no .NET SDK, Windows or PowerShell. No WPF prototype, actual signing, or runtime/license verification has been performed. If the spike fails twice or reveals material complexity, reassess alternatives per M8 Standards before adding workarounds. The maintainer must approve the architecture before a committed implementation.
