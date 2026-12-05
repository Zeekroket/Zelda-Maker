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
