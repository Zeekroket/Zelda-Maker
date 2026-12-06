# Roadmap 01 — Functional Game Boy Color Editor

Status: active; 3/12 work packages accepted. Scope approved on 2026-12-06; planning [#30](https://github.com/Zeekroket/Zelda-Maker/issues/30) merged through PR #31. Development version remains 0.1.0-dev; no release or tag authorized.

## Goal and scope

Deliver the first functional product increment from an authorized local Link's Awakening DX US v1.2 ROM through visual editing to verified native ROM/IPS output and playable SameBoy/original hardware results. Implement complete contextual overworld terrain and object editing, not a representative allowlist. Buildings composed of overworld objects are covered for verified graphical footprints only; entrance/warp and quest semantics are separate. Preserve the full eventual product scope and all Roadmap 00 decisions.

Read-only native structural inventory spans all known domains; navigation is available for verified contexts. Preserve unrelated native records and explicitly track unresolved records and coverage gaps. Full NPC, enemy, boss, item, building/entrance, dungeon, dialogue, quest, progression and audio editing follows later roadmaps; no category is silently discarded. No SNES, new architecture, embedded emulator, game-engine framework, plugin system, cloud/account/AI/telemetry, automatic legacy migration, language/license/naming/distribution decision or public release.

Use adopted C#/.NET 10 LTS/WPF, independent editor core and Game Boy adapter, versioned JSON, existing product-owned build/test/packaging and M8-Dev entry points, framework-dependent deployment, external SameBoy, A2 editor default, native integer physical-pixel rendering, local-first non-destructive operation and explicit signing authorization. Follow [product scope](docs/PRODUCT.md), [architecture](docs/ARCHITECTURE.md), [UX contract](docs/UX-DESIGN.md), [ROM inventory](docs/ROM-INVENTORY.md), [asset contract](docs/ASSET-CONTRACT.md), [security](SECURITY.md) and [contribution workflow](CONTRIBUTING.md).

## Work packages

P0 = required functional implementation; P1 = mandatory qualification and acceptance, not optional. All packages initially planned. Create a focused issue when each package starts; link any necessary scoped sub-issues without changing the approved package scope. Tests start with WP-01, not only in WP-11.

| ID | Work package | Priority | Dependencies (R01-WP) | State |
| --- | --- | --- | --- | --- |
| R01-WP-01 | Editor Core & Solution Structure | P0 | Roadmap 00 | Accepted ([#32](https://github.com/Zeekroket/Zelda-Maker/issues/32)) |
| R01-WP-02 | ROM Identity & Native Reader | P0 | 01 | Accepted ([#36](https://github.com/Zeekroket/Zelda-Maker/issues/36)) |
| R01-WP-03 | Room, Map & Native Data Model | P0 | 02 | Accepted ([#40](https://github.com/Zeekroket/Zelda-Maker/issues/40)) |
| R01-WP-04 | Authentic Game Boy Color Rendering | P0 | 03 | Planned |
| R01-WP-05 | Logical Asset Catalog | P0 | 03, 04 | Planned |
| R01-WP-06 | Functional Maker Workspace | P0 | 01, 04, 05 | Planned |
| R01-WP-07 | Terrain & Object Editing | P0 | 05, 06 | Planned |
| R01-WP-08 | Project Management & Recovery | P0 | 01, 03, 07 | Planned |
| R01-WP-09 | Native ROM Builder & IPS Export | P0 | 02, 03, 07, 08 | Planned |
| R01-WP-10 | SameBoy Build & Play | P0 | 09 | Planned |
| R01-WP-11 | Functional Qualification | P1 | 01–10 | Planned |
| R01-WP-12 | Roadmap Acceptance | P1 | 11 | Planned |

### R01-WP-01 — Editor Core & Solution Structure

Goal: extend the existing WPF foundation with the adopted independent C# boundaries, typed identities, project state, reversible commands and product-owned tests.

Acceptance:
- UI-independent editor core; native ROM logic resides in the Game Boy adapter.
- Tested atomic reversible command foundation.
- Existing build, signing, packaging and M8-Dev contracts retained; no unnecessary dependencies.
- Existing and relevant new regression tests pass.

2026-12-06 — R01-WP-01 accepted by maintainer. [#32](https://github.com/Zeekroket/Zelda-Maker/issues/32) closed; [PR #33](https://github.com/Zeekroket/Zelda-Maker/pull/33) squash merged at `58bed317bd8a7556dbf8745bf543baa5bfcdcc18`, identical tree to reviewed head `1c0b6373337941a1eacc6f31ccba6edb17998cad`. Local M8-Dev v0.2.3 PASS_LOCAL on the exact clean commit: 42/42 named assertions, including 17 Core assertions, three rejection exits and six build steps separately; source integrity PASS, SDK 10.0.404, zero resolved NuGet packages, nine manifest artifacts. [Exact-head CI](https://github.com/Zeekroket/Zelda-Maker/actions/runs/47707493797) SUCCESS, including unsigned installed/portable packaging. Local cleanup BLOCKED after three attempts; tracked separately in [M8 #22](https://github.com/Zeekroket/M8/issues/22), cause unverified. Local structured report reviewed; raw binaries/logs not independently inspected. Scope limited to independent Core/GameBoy boundaries, immutable logical snapshots, atomic commands/history and synthetic regression. No ROM reading, native editing, functional UI, gameplay, signing or release acceptance. #14 and #28 remain open. Next: R01-WP-02 — ROM Identity & Native Reader.

### R01-WP-02 — ROM Identity & Native Reader

Goal: production read-only ROM reader; reuse verified research knowledge, not legacy code by default.
- Identify exact supported US v1.2 source identity, size and revision; reject malformed, damaged and unsupported inputs.
- Validate bounded pointers, banks, offsets, lengths and arithmetic; deterministic reads.
- Preserve source bytes; synthetic positive and negative checks and authorized local comparison with research inventory.

2026-12-06 — R01-WP-02 accepted by maintainer. [#36](https://github.com/Zeekroket/Zelda-Maker/issues/36) closed; [PR #37](https://github.com/Zeekroket/Zelda-Maker/pull/37) squash merged at `ea3d45535b1413a3bff870a5dde6f0aba2d432e7`. Main tree verified as previous main plus exactly the eight reviewed files from head `7ea4ce1a1e8813a3af38471ad498b0f740fac372` (PR #35 documentation merged first). Local M8-Dev v0.2.3 PASS_LOCAL: 56/56 named assertions including 14 new native-reader assertions; three rejection exits and six build steps separately; exact clean source, integrity PASS, SDK 10.0.404, zero resolved NuGet packages. [Exact-head CI](https://github.com/Zeekroket/Zelda-Maker/actions/runs/47711378548) SUCCESS including unsigned packaging. Authorized local ROM probe PASS_LOCAL_ROM, all six named checks passed; 789 primary rooms, 18,739 non-warp object commands, 391 warps, 800 entity slots, 1,752 placements, 211 distinct observed IDs; deterministic read, modified-image rejection and unchanged source identity. Structured report and console reviewed, raw local ROM/binaries/logs not independently inspected. Cleanup BLOCKED again, [M8 #22](https://github.com/Zeekroket/M8/issues/22). Seven alternate candidates, eleven unresolved slots, storage/context reconciliation remain WP-03/#14; no native writes, rendering, gameplay, signing or release. #14/#28 remain open. Next R01-WP-03.

### R01-WP-03 — Room, Map & Native Data Model

Goal: distinguish logical rooms, native storage and logical assets.
- Model room/map/variant identity; account for all known structural room and entity slots and other known native domains.
- Preserve eleven unresolved slots and seven alternate candidates; recognize shared storage, aliases and record boundaries.
- Separate object, entity, reward and warp namespaces; preserve unrelated data and unknowns.
- Baseline: 800 room slots, 789 primary streams, 19,002 object commands including alternates, 1,752 entity placements, 251 known dispatch IDs, 397 warp commands and 348 structural destinations. These are structural counts, not functional asset coverage.

2026-12-07 — R01-WP-03 accepted by maintainer. [#40](https://github.com/Zeekroket/Zelda-Maker/issues/40) closed; [PR #41](https://github.com/Zeekroket/Zelda-Maker/pull/41) squash merged at `916939afc184e56658fa48f005827d91184cf26b` after [PR #39](https://github.com/Zeekroket/Zelda-Maker/pull/39) (`b7496e1c59423d46f7405ed190f8c9da7456a512`). Combined main tree verified against both reviewed heads; only the seven reviewed implementation files added to the reconciled WP-02 documentation tree. Exact reviewed head `8c803b1eec7ca1f1cb44257f84aafa3139bd6f93`: local M8-Dev v0.2.4 PASS_LOCAL, clean source/integrity PASS, 75/75 named assertions (19 model checks), three separate rejection exits and six build steps successful, SDK 10.0.404, zero resolved NuGet packages, nine artifact manifest entries, unsigned. [Exact-head CI](https://github.com/Zeekroket/Zelda-Maker/actions/runs/47717308213) SUCCESS. Authorized local PASS_LOCAL_INVENTORY, 17/17 checks, deterministic schema-1 snapshot and unchanged original ROM identity. All historical structural counts reconciled after correcting revision-specific alternate, sprite and background table interpretations. Nominal 81 background contexts / 2,598 pairs; separately substituting room-07 candidate yields 82 / 2,611. Nine explicit gaps retained. Local structured report and console reviewed; raw ROM/binaries/logs not independently inspected. Cleanup BLOCKED after three attempts; [M8 #22](https://github.com/Zeekroket/M8/issues/22) remains open. Structural acceptance only: no runtime, authentic rendering, editing, gameplay, signing, release or distribution acceptance; #14/#28 remain open. Next R01-WP-04 — Authentic Game Boy Color Rendering.

### R01-WP-04 — Authentic Game Boy Color Rendering

Goal: reconstruct authentic local ROM graphics for complete contextual overworld terrain/object coverage.
- Native tile decode, metatile composition, context, CGB palette/attributes, flips, transparency, composition and relevant animation.
- Pixel-exact standard 160x128 room canvas, integer physical-pixel replication, correct pointer mapping across zoom/DPI.
- Fresh exact-revision SameBoy comparisons; verify canonical color words separately from display correction.
- No monochrome legacy frames/sheets or unverified dynamic entity/other-context rendering described as authentic.

### R01-WP-05 — Logical Asset Catalog

Goal: recognizable maker-facing assets rather than native IDs.
- Stable logical identities, versioned native bindings and contextual appearances; authentic verified previews, footprints and placement rules.
- Search, category/context filters, visible invalid-placement reasons and advanced native diagnostics.
- Complete reconciliation of scoped terrain/object categories. Other known domains and unresolved/runtime-only roles remain traceable; no arbitrary allowlist.

### R01-WP-06 — Functional Maker Workspace

Goal: implement the accepted WPF UX contract, not redesign it.
- New/Open project workflow, A2 default, central canvas, searchable left catalog, right inspector, room/map navigation for verified contexts.
- Selection and full footprint preview, zoom/pan/grid, project name/dirty state, keyboard and accessibility support.
- Preserve edits on navigation; retain valid view on invalid destination.

### R01-WP-07 — Terrain & Object Editing

Goal: complete contextual overworld terrain/object operations.
- Place, replace, select, drag with anchor, remove, copy, eyedropper, undo and redo with equivalent keyboard controls.
- Verify logical footprint, collision and placement semantics; invalid operations preserve state, unrelated layers and records.
- Atomic undo/redo across affected records; navigation, rejected and no-op edits do not create history entries.
- Native write and gameplay tests per applicable context, coordinated with WP-09/11; no category acceptance without applicable evidence. No arbitrary allowlists or hidden exclusions.

### R01-WP-08 — Project Management & Recovery

Goal: implement the accepted local storage/security/recovery contract.
- New/Open/Save/Save As; versioned JSON, stable project and exact ROM identities, logical edits and restored context.
- Save/Discard/Cancel, dirty state, atomic save and last-good preservation; detect external changes and concurrent writers.
- Recovery after failure/interruption, moved ROM revalidation, installed/portable isolation; no automatic legacy migration.
- Enforce supported schema, canonical paths and file identity, alias/race protection and bounded input validation per SECURITY.md.

### R01-WP-09 — Native ROM Builder & IPS Export

Goal: reproducible native output from original ROM plus validated edits.
- Byte-identical no-op output; deterministic repeat output; correct native serialization, safe alias/capacity/relocation behavior and checksums.
- Preserve unrelated records, original ROM and project; IPS round-trip equals generated ROM.
- Stage, verify and commit output atomically; failure/cancellation preserves last-good output; actual scoped gameplay evidence.

### R01-WP-10 — SameBoy Build & Play

Goal: one-action verified native build and play.
- Configure existing local SameBoy; build and validate project before launch; safe argument passing.
- Explain missing emulator/build failure; do not launch on failed build.
- Valid output survives launch failure with clear retry; edited content visible and playable.
- No implicit emulator download, installation or distribution.

### R01-WP-11 — Functional Qualification

Goal: qualify the functional increment against applicable M8 gates.
- Exact clean commit local regression and exact-head GitHub Actions success; positive/negative end-to-end checks.
- Authentic graphics, native integrity/determinism, SameBoy gameplay and original hardware milestone evidence.
- Windows keyboard, Narrator/UI Automation, focus, contrast and real DPI transitions; failure, concurrency, cancellation and recovery checks.
- Actual dependency/provenance/security review; local signed functional development build only after explicit authorization.
- No protected game content or private evidence in GitHub/CI.

### R01-WP-12 — Roadmap Acceptance

Goal: formal bounded acceptance of the increment.
- Prior eleven packages accepted, linked implementation issues resolved, scope/architecture review and QG-01–09 individually assessed.
- Reconcile achieved coverage with #14 and remaining qualification with #28; neither umbrella issue closes merely because this roadmap closes.
- Accurate README/About, ROADMAP, HANDOVER and CHANGELOG; exact accepted source/evidence and explicit maintainer acceptance.
- No automatic product/release acceptance, v0.1.0 publication or tag.

## Coverage, risks and quality gates

[Coverage obligation #14](https://github.com/Zeekroket/Zelda-Maker/issues/14) remains open; WP-02/03/04/05/07/09/11 contribute evidence. Track structural, semantic, rendering, editor-operation, native-integrity and gameplay evidence separately per contextual denominator; expand denominators on discovery. Unknowns remain explicit, never count placeholders as verified. Resolve in-scope category obligations before category/roadmap acceptance. [Release qualification #28](https://github.com/Zeekroket/Zelda-Maker/issues/28) remains open; WP-08/09/10/11/12 contribute evidence. Neither obligation is waived.

| Gate | Roadmap 01 evidence target |
| --- | --- |
| QG-01 | Functional editor and gameplay |
| QG-02 | Source/project/output integrity |
| QG-03 | Actual components and provenance |
| QG-04 | Safe imports, paths and processes |
| QG-05 | Production WPF accessibility |
| QG-06 | Undo, storage, build and recovery |
| QG-07 | Existing packaging regression; full release qualification later |
| QG-08 | Accurate functional documentation and limitations |
| QG-09 | Exact source, evidence and explicit acceptance |

Record actual passed/failed/blocked/not run/not applicable statuses with evidence and rationale; no advance passes. High risks: native aliases/relocation (bounds and integrity), authentic CGB rendering (fresh exact-build comparisons), missing semantics (contextual reconciliation), visually correct but unplayable edits (independent gameplay), storage corruption (staged atomic transactions). Other risks: DPI (proven replication path), dependency/CI aging (targeted maintenance), scope creep (focused issues and reassessment). Do not defer relevant tests until WP-11. Follow M8 simplest-viable-solution checkpoint and reassess on material complexity or at most two failures.

## Definition of done and workflow

On Windows, start the editor, select an authorized exact ROM, create a project, open A2 with authentic graphics, navigate verified contexts, visually edit terrain/objects, undo/redo, save/close/reopen, Build & Play, demonstrate edited gameplay, verify native ROM/IPS and original source preservation, and verify applicable original hardware gameplay. Complete all twelve WPs with explicit acceptance; no unresolved in-scope functional obligations relabeled as passed. Keep private ROMs, projects, extracted graphics, saves, generated ROMs and evidence local.

One focused issue, branch and PR per coherent change; product-owned regression through M8-Dev, exact-head CI, explicit maintainer approval before squash merge, then close issue and update roadmap/handover. Signing, local authorized ROM/Windows/gameplay/hardware checks, scope/architecture changes and merge approval require maintainer intervention as applicable. Preserve existing legacy/reference evidence. Next: R01-WP-01 after planning PR merge.

---

# Historical roadmap

# Roadmap 00 — Product & Technical Foundation

Status: closed (12/12 accepted) effective only on the approved squash merge of the [WP-12 foundation acceptance record](docs/FOUNDATION-ACCEPTANCE.md). Before that merge, 11/12 are accepted; local tools merge confirmation, exact-head CI and explicit maintainer approval are mandatory. Product and release acceptance remain separate.

| ID | Work package | State | Exit criterion |
| --- | --- | --- | --- |
| WP-01 | Product Vision & Scope | Accepted — 2026-12-06 ([#1 / PR #2](https://github.com/Zeekroket/Zelda-Maker/pull/2)) | Explicit scope and acceptance outcomes |
| WP-02 | Legacy POC Assessment | Accepted — 2026-12-06 ([#5](https://github.com/Zeekroket/Zelda-Maker/issues/5)) | Inventory, bounded v0.4.3.1 snapshot baseline and reuse decisions accepted; original archive-chain proof remains unverified |
| WP-03 | Technology & Architecture | Accepted — 2026-12-06 — [#9](https://github.com/Zeekroket/Zelda-Maker/issues/9) | Compare alternatives; measured spike and maintainer decision |
| WP-04 | ROM Engine & Asset Research | Accepted — 2026-12-06 (structural baseline) — [#12](https://github.com/Zeekroket/Zelda-Maker/issues/12) | Versioned structural inventory and verification plan; full semantic/appearance coverage remains a separate explicit obligation |
| WP-05 | UX Design & Interaction Model | Accepted — 2026-12-06 (UX contract) — [#15](https://github.com/Zeekroket/Zelda-Maker/issues/15) | Maker workflow, accessibility and reference prototype |
| WP-06 | Repository & Development Standards | Accepted — 2026-12-06 ([#3 / PR #4](https://github.com/Zeekroket/Zelda-Maker/pull/4)) | Independent public repo, issue/PR policy, authoritative roadmap and maintained README/About |
| WP-07 | Build & Code Signing | Accepted — 2026-12-06 (signed foundation) — [#17](https://github.com/Zeekroket/Zelda-Maker/issues/17) | First actual signed Windows build and verification |
| WP-08 | Storage, Security & Dependencies | Accepted — 2026-12-06 (design only) — [#18](https://github.com/Zeekroket/Zelda-Maker/issues/18) | Data paths, inventory, threat and recovery plan |
| WP-09 | Automated Testing & CI | Accepted — 2026-12-06 (foundation CI) — [#21](https://github.com/Zeekroket/Zelda-Maker/issues/21) | Product-owned tests and exact-head CI |
| WP-10 | Installer & Portable Distribution | Accepted — 2026-12-06 (local development packaging) — [#23](https://github.com/Zeekroket/Zelda-Maker/issues/23) | Approved distribution model and actual artifact/upgrade tests |
| WP-11 | M8-Dev Integration | Accepted — 2026-12-06 (validated local integration) — [#25](https://github.com/Zeekroket/Zelda-Maker/issues/25) | Product-owned runner entry points and isolated evidence |
| WP-12 | Foundation Acceptance | Accepted effective on approved merge of this record — [#27](https://github.com/Zeekroket/Zelda-Maker/issues/27) | Explicit maintainer acceptance of foundation and remaining risks |

Accepted: [#1 / PR #2](https://github.com/Zeekroket/Zelda-Maker/pull/2) squash merged at `23d78caa9619f252786641405b4378b3da16147f`; issue closed and public About verified. [PR #4](https://github.com/Zeekroket/Zelda-Maker/pull/4) squash merged at `43c34692572d5a0afc69c0f778969301e4145606`; issue #3 closed. The maintainer accepted WP-01 and WP-06 on 2026-12-06. WP-02 accepted with the bounded installation snapshot as reference after [PR #8](https://github.com/Zeekroket/Zelda-Maker/pull/8), merged at `47ea8910b1ac7c811f7971bbbd26bd33f337e739`. WP-02 acceptance recorded by [PR #10](https://github.com/Zeekroket/Zelda-Maker/pull/10) and WP-03 architecture adoption by [PR #11](https://github.com/Zeekroket/Zelda-Maker/pull/11); both squash merged. WP-04 structural baseline accepted in [PR #13](https://github.com/Zeekroket/Zelda-Maker/pull/13), squash merged at `e80d312787acafafb7dc18ee645ec701198e7d0c`; #12 closed. WP-05 UX contract accepted in [PR #16](https://github.com/Zeekroket/Zelda-Maker/pull/16) at `0311801bd3f260d0e63637413333fd84e14a654c`; WP-08 design accepted in [PR #19](https://github.com/Zeekroket/Zelda-Maker/pull/19) at `6d7a5035ca2258e5ff825437b007bcafb0f8b0f9`; both squash merged and issues closed. WP-07 signed foundation accepted in [PR #20](https://github.com/Zeekroket/Zelda-Maker/pull/20) at `5353ad1df4843b5e96fbbebe843a042f214037f1`, identical tree to locally validated candidate; #17 closed. WP-09 accepted in [PR #22](https://github.com/Zeekroket/Zelda-Maker/pull/22) at `dd2086adeafbde5ab9a252b83eaeb56ec7f7675c`, identical tree to successful exact-head CI; #21 closed. WP-10 accepted in [PR #24](https://github.com/Zeekroket/Zelda-Maker/pull/24) at `125af46cd2b0954fb1ca9730bc94f26137f7084c`, identical tree to successful unsigned CI and signed local package/lifecycle validation; #23 closed. WP-11 accepted in [PR #26](https://github.com/Zeekroket/Zelda-Maker/pull/26) at `24f8fd3934c7354d6b10b844867769852ef3ae27`, identical tree to successful exact-head CI and local M8-Dev validation; #25 closed. WP-12 [#27](https://github.com/Zeekroket/Zelda-Maker/issues/27) consolidates the [foundation acceptance record](docs/FOUNDATION-ACCEPTANCE.md). The original complete logical/semantic inventory and verification obligations are not considered passed by structural research; preserve them for all functional category acceptance, including unresolved roles, graphics, item/reward paths, progression and audio. License selection, complete product qualification and public distribution remain separate. No product quality gate or production build is accepted by the architecture spike. A new v0.1.0 is a future milestone, not an existing release. Preserve the legacy v0.4.3.1 archive separately.

Full semantic and functional coverage remains tracked in [issue #14](https://github.com/Zeekroket/Zelda-Maker/issues/14). This obligation stays open independently of the accepted WP-04 structural research baseline.

Product-wide qualification obligations remain open in [#28](https://github.com/Zeekroket/Zelda-Maker/issues/28). Proposed next roadmap: first functional Game Boy Color editor vertical slice; actual scope and acceptance criteria require separate roadmap planning. No release or tag is authorized.
