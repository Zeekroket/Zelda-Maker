# Architecture decision — WP-03

Initial proposal: 2026-12-05. Decision candidate supported by spike evidence: 2026-12-06; effective only after explicit approval and merge.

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

The original environment blocker was resolved by running the isolated spikes on the maintainer's Windows machine. If the spike fails twice or reveals material complexity, reassess alternatives per M8 Standards before adding workarounds. The maintainer must approve the architecture before a committed implementation.

## Spike results — 2026-12-06

Evidence: [issue #9](https://github.com/Zeekroket/Zelda-Maker/issues/9), maintainer console output and manual observations. Local source-only spike archives were inspected; their project files declare no external NuGet PackageReference, and restore configuration clears package sources. These are isolated prototypes, not production source or exact-head product CI.

| Check | Result | Evidence boundary |
| --- | --- | --- |
| WP03-01 Environment | PASS — prerequisites and builds | Windows 11 Pro x64 build 26300, PowerShell 5.1, SDK 10.0.404, .NET and Windows Desktop Runtime 10.0.15; actual Windows builds succeeded |
| WP03-02/03 Initial WPF spike | FAIL — 6/8 | Direct WPF integer magnification at 2x and 3x failed exact pixel checks; 1x, alpha and command checks passed |
| WP03-02/03 Revised WPF spike | PASS — 17/17 | Explicit integer pixel replication, physical-pixel presentation at 1x/2x/3x, four simulated DPI settings, alpha overlay, pointer mapping, placement/replacement, atomic move and undo, invalid move preservation |
| Manual UI | PASS — 6/6 | Maintainer confirmed placement/replacement, drag, Ctrl+Z, Delete, sharp pixels at three zoom levels and keyboard focus |
| WP03-04 ROM spike | PASS — 10/10 | US v1.2 identity and invalid identity rejection, exact no-op, one A2 entity edit matching legacy ROM and IPS digests, repeatability, entity readback and other rooms, global checksum, IPS round-trip and source preservation |
| WP03-05 Signing | PASS — local spike | Staged WPF executable signed using CN=Zeekroket, Authenticode SHA-256, DigiCert timestamp; expected signer, Valid signature, final SHA-256 and execution exit 0 verified on maintainer machine |

The first failed run is retained; the second run solved the rendering problem without a new dependency. 27/27 automatic checks passed across the latest two separate spikes. No real monitor-DPI transition, full accessibility, full ROM coverage, gameplay or physical hardware qualification is claimed. Signed JSON and raw build logs remain local and have not been independently reviewed; exit code alone is not a full acceptance record.

## Dependency and license screening

Reviewed 2026-12-06 for architecture feasibility, not distribution approval.

| Dependency | Role / observed version | License and provenance screening |
| --- | --- | --- |
| Microsoft .NET SDK | Build only; 10.0.404 | Official Microsoft SDK distribution is the intended source; actual installed artifact origin and digest not independently verified |
| .NET Runtime / WPF | Framework-dependent Windows Desktop Runtime 10.0.15 | Source projects MIT; Windows binaries can carry .NET Library License or Windows SDK License terms, so not all runtime files are MIT. Use an officially obtained separate runtime initially, not a copied runtime bundle |
| SameBoy | Existing local Windows SDL v1.0.5; external emulator | Local snapshot includes Expat license and additional binaries/resources; use the existing user-configured executable, not an embedded or redistributed emulator. Exact binary provenance, additional components and notices still require review before distribution |
| DigiCert timestamp service | Explicit signing-time network operation only | Existing signing workflow verified; not a mandatory application runtime service |
| Additional NuGet packages | None declared in the two spike project files | Offline restore with cleared sources succeeded according to the test workflow; exact resolved SDK/assembly inventory to be collected for product builds |

Sources: [Microsoft .NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy), [.NET runtime license](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT), [WPF license](https://github.com/dotnet/wpf/blob/main/LICENSE.TXT), [Windows runtime licensing](https://github.com/dotnet/core/blob/main/license-information-windows.md), [framework-dependent deployment](https://learn.microsoft.com/en-us/dotnet/core/deploying/), [SameBoy license](https://github.com/LIJI32/SameBoy/blob/master/LICENSE). The local SameBoy license was inspected; an exact upstream v1.0.5 tag could not be independently retrieved in this review. .NET 10 is LTS with published support through 2028-11-14. Keep supported patches current through reviewed dependency updates.

WP-08/WP-10 and QG-03 retain actual installer/runtime provenance, version, hash, advisory, notice, binary-license and distribution-role review. The application's own license and public distribution approval remain separate. No runtime, emulator, Nintendo content or legacy source is redistributed by this decision.

## Proposed adoption decision

Adopt option B: C#/.NET 10 LTS and WPF, with an independent C# editor core, C# Game Boy adapter, explicit native-pixel replication and a DPI-aware presentation path. Use the existing external SameBoy workflow; no Python worker or embedded emulator. Start with framework-dependent development builds; the installer/portable packaging choice remains WP-10.

Option A reduces porting effort but preserves the old UI coupling and requires a major editor redesign. Option C increases runtime and IPC obligations without demonstrated benefit for the verified slice. Option B satisfies the measured representative UI, deterministic native ROM and signing requirements with one application language and no additional declared package dependency. Preserve the accepted legacy snapshot as behavioral reference, not as production implementation.

The architecture decision and bounded WP-03 acceptance take effect only upon explicit maintainer approval and merge of this PR. No production implementation or release is approved by the spike alone. Carry forward remaining evidence under WP-04/05/07/08/09/10, and reassess if new evidence shows the selected stack cannot meet requirements.
