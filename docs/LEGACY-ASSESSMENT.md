# Legacy assessment — WP-02

Date: 2026-12-05. Baseline: reconstruct v0.4.3.1 by applying the eleven archived update/install ZIPs in release order (v0.1 through v0.4.3.1). This is an archive reconstruction, not an exact Git commit or a copy of the maintainer's live installation. See private local evidence accompanying this package, not committed to the repository.

| Area | Observed implementation | Consequence |
| --- | --- | --- |
| UI | `world_editor.py`: Tkinter, fixed room canvas, horizontal palette, explicit terrain/object/entity modes | Technical model leaks into maker experience |
| Start | `Editor.__init__`: `rid=0x83`, `roomvar='83'` | Test default rather than requested A2 |
| Terrain | `TERRAIN` contains 6 IDs; `choices()` intersects room-local floor/overlay | Not a complete terrain catalog |
| Objects | `terrain.py` handles native macro footprints; `World` placement specializes rock and tree | Most structures are not placeable as complete objects |
| Entity records | `entities.py` reads 800 records; 251 named ID entries | Record support does not establish gameplay or graphics support |
| Sprites | `sprite_catalog.py` uses hand-mapped static 16×16 frames, sheet fallback and markers; `INK` is one fixed monochrome palette | 35 poses, 145 sheets, 71 missing links in catalog test; no original CGB color rendering for entities |
| Background | `export_world.py` / `render_tile()` decode room-local CGB metatiles, attributes and palettes | Different rendering path from sprites; useful research, not a unified asset model |
| Project | JSON v1–5 import, v5 export; direct file writes | Needs transactional persistence and reviewed compatibility policy |
| ROM | Original identity check, separate room/entity/warp writers, checksums and IPS | Good reference for deterministic tests; separate writes and final output require transaction review |
| Build & Play | External configured SameBoy process | Preserve user-facing workflow; no embedded core required |
| Update | Hash-gated PowerShell update with backup | Useful recovery reference; no established signed release process |

## Current evidence

All six non-GUI suites `test_v022`, `test_v03`, `test_v04`, `test_v041`, `test_v042`, `test_v043` passed against the reconstructed source under Linux. `test_v0431` passed with a virtual X display. These are legacy-only results, not acceptance for the reset. Older GUI suites were not rerun. Windows/SameBoy/hardware were not exercised in this audit. User reported v0.4.2 Windows/SameBoy acceptance and initial POC original hardware success earlier; visual UX acceptance remains open for later versions.

## Reuse decision

Retain source archives and existing installed project untouched. Reuse behavioral contracts, known ROM facts and test scenarios; do not blindly port the Tkinter implementation, narrow allowlists or unverified sprite assumptions. Review provenance and licensing of external reference code/data before incorporating it. New implementation begins only after architecture review. No source deletion, migration or redistribution is approved by this assessment.

## Installation snapshot review (2026-12-06)

A maintainer-supplied local installation snapshot was inspected independently. Active editor source declares v0.4.3.1, and its original ROM matches the declared US v1.2 identity. The snapshot includes source backups, but not the eleven historical update/install archives or the seven historical test suites and reports. Equivalence with the earlier reconstruction is not established. The README still describes v0.1.

The included older regression test fails against the active source because it expects an obsolete editable-record representation. The test was not changed. Separate targeted checks on the active source support the no-op, preview, deterministic build, project persistence, IPS round-trip, input rejection, reset and input preservation contracts. Existing archived build outputs also agree with their respective IPS patches. These limited checks do not replace the historical suites or establish gameplay correctness. Windows UI, emulator execution, physical hardware and full catalog remain unverified in this review. The original snapshot was preserved unchanged. Detailed hashes and test evidence remain private.

### Accepted bounded baseline (2026-12-06)

Use the inspected v0.4.3.1 installation snapshot as the behavioral reference for the reset, not as a verified reconstruction of the entire release chain or a release candidate. Keep the historical reconstruction and reported test results as separate historical evidence. The missing archive-chain proof and failed obsolete regression test remain explicit limitations. The maintainer explicitly accepted this alternative evidence boundary on 2026-12-06. It replaces the original archive-chain acceptance requirement for WP-02; that original criterion remains unverified, not passed. The failed historical regression test remains a recorded limitation. Revalidate relevant behaviors using new product-owned tests during WP-03/WP-04/WP-09. External code and data provenance review remains mandatory before reuse.

WP-02 is accepted within this bounded scope. WP-03 [#9](https://github.com/Zeekroket/Zelda-Maker/issues/9) will use the snapshot as its behavioral reference. No new application, architecture, migration or release is accepted by this decision.
