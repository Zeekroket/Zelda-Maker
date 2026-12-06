# ROM and asset inventory — WP-04 research

Date: 2026-12-06. Issue [#12](https://github.com/Zeekroket/Zelda-Maker/issues/12). This is an observed structural inventory, not a complete maker catalog or product acceptance.

## Method and evidence boundary

Read the accepted v0.4.3.1 installation snapshot and its identity-checked US v1.2 ROM (1 MiB) locally. The legacy reader provides overworld graphics/context and entity evidence; a separate bounded room-stream parser reconciles the primary overworld counts and investigates indoor and alternate streams. Parsing checks pointer and bank bounds, command lengths and stream terminators. Source bytes were verified unchanged after the read-only runs. No writes, emulator execution or gameplay tests were performed. The identity rejection contract was exercised in WP-03; a new independent full inventory reader is not yet a production implementation.

Counts are logical table entries or observed commands, not distinct playable rooms, artwork or maker assets. No original ROM bytes, asset images, private paths, raw inventory or local hashes belong in this public report.

## Room streams

| Group | Logical primary streams parsed | Distinct start offsets within group | Object commands | Warp commands |
| --- | ---: | ---: | ---: | ---: |
| Overworld | 256 | 255 | 6401 | 114 |
| Indoor A | 256 | 254 | 5710 | 112 |
| Indoor B | 255 | 244 | 6269 | 163 |
| Color Dungeon (reference-defined primary subset) | 22 | 22 | 359 | 2 |
| Primary total | 789 | Not deduplicated across groups | 18739 | 391 |
| Seven alternate candidates | 7 | Not deduplicated | 263 | 6 |

Six overworld alternates follow the legacy v1.2 operand evidence. The additional Indoor A alternate was located by a v1.2 operand candidate and parsed within its bank. The association and runtime selection rules require further confirmation. The Color Dungeon pointer area contains ten further repeated pointer values beyond the 22 reference-defined entries; do not assume these are playable Color Dungeon rooms or discard them without reconciliation. Indoor B slot FF is not included in the reference-defined 255-entry table. Reconcile the remaining slots, overlapping/aliased records, room templates, layouts, map identity and all warp destinations before claiming full room coverage.

The primary overworld includes 20,480 overlay positions, 239 observed overlay IDs, 217 object IDs, 615 commands across nine recognized macro IDs, 81 background context tuples and 2,598 observed metatile/context pairs. A context tuple is tileset, animation, palette index, attribute bank and attribute address; it is not proof of distinct visual appearance. Indoor A, Indoor B and Color Dungeon contain 158, 178 and 80 observed object IDs respectively. Their object namespaces and templates must not be conflated with overworld IDs.

## Entities and visual coverage

| Slot range | Slots | Entity placements | Distinct observed IDs within group |
| --- | ---: | ---: | ---: |
| Overworld | 256 | 495 | 81 |
| Indoor A | 256 | 693 | 92 |
| Indoor B | 256 | 497 | 102 |
| Color Dungeon / special | 32 | 67 | 26 |
| Total | 800 | 1752 | 211 distinct across groups |

654 slots contain entities. Legacy names cover 251 IDs, including 40 not observed as placed room entities. There are 198 distinct four-slot configurations and 691 observed entity/configuration pairs. The 800 entity slots do not imply 800 distinct playable rooms.

Legacy global catalog: 35 static frame links, 145 sheet-only links and 71 missing links. Across 1159 observed room/entity-ID pairs, 203 yield a frame, 604 a sheet and 352 no link. Frames use a fixed monochrome palette, so none qualify as independently verified authentic CGB rendering from this evidence. Category labels in the old editor are editorial, not verified engine semantics. Legacy write support is limited to six terrain IDs, rock/tree placement and 16 eligible reciprocal entrance swaps; eight overworld rooms are protected. These are historical limitations, not new product scope.

## Remaining research and evidence plan

| WP04 item | Current evidence | Remaining work |
| --- | --- | --- |
| 01 ROM identity/structure | Exact revision; bounded parsing; source preserved | Independent inventory reader, pointer and overlap reconciliation |
| 02 Terrain/objects | Observed overworld and indoor stream counts | Logical compositions, templates, collision, placement rules, all contexts |
| 03 NPC/enemy/boss | All 800 entity slots parsed; ID and slot-context counts | Engine handler classification, runtime-only effects, appearance and behavioral constraints |
| 04 Items | Separate inventory and chest tables identified in reference documentation | Native table offsets, item namespaces, rewards and state validation on v1.2 |
| 05 Buildings/warps | Native warp command inventory | Destination resolution, reciprocal routes, side-view and script-dependent transitions |
| 06 Interiors/dungeons | Primary and alternate streams parsed | Map layouts, room templates, side-view contexts, aliases and reserved slots |
| 07 Dialogue/quests | Reference pointer/bank and event structures identified | Validate exact v1.2 tables, control codes, triggers, effects, flags and progression dependencies |
| 08 Graphics/colors | Legacy background contexts, sprite-slot inventory | Derive actual OAM composition, attributes, flips, palette selection and animation; compare with SameBoy |
| 09 Asset model | Existing asset contract; measured structural denominators | Reconcile logical assets and contextual appearances; keep unknowns explicit |
| 10 Coverage | Structural baseline established | Independent rendering, placement, native writes, integrity, gameplay and hardware verification matrix |

Initial exploratory dialogue-table probes were ambiguous; the native engine lookup and record count were subsequently corroborated, as documented below.

## Reference provenance

- [LADXR](https://github.com/daid/LADXR/tree/0bb22644660e55075f59cbd9275befa1154b187b) (MIT license; upstream README targets English v1.0). Consulted room-table definitions as research leads, not as authoritative v1.2 locations or imported implementation.
- [LADX-Disassembly](https://github.com/zladx/LADX-Disassembly/tree/2a5c2c0d6df93a54df81ae9e1fe28b5c2fd60d03): ROM map, room and map structures, chest/inventory distinction, dialogue pointers/bank flags, dungeon events and sprite palette references. No repository license declared in metadata. Reference only; do not copy disassembled game code, data, assets or texts into this project.
- [Game-engine documentation](https://github.com/zladx/LADX-Disassembly/wiki/Game-engine-documentation): room groups and map layouts.

No external code or game content copied into this report. Source and license review remains required before reuse. The structural and runtime corroboration increments below extend this evidence. WP-04 remains open until explicit acceptance.

## Independent read-only reconciliation

A second local research reader was executed on the supplied archive. It checked the exact original US v1.2 identity, bounds, terminators, sprite-slot indices and graphics references, and retained a private versioned record inventory. Twelve synthetic checks passed, including identity rejection, invalid pointers, truncated and unterminated streams, malformed BESS input, warp group selection and pixel decoding/flips/transparency. The source archive was SHA-256 checked before and after the run and remained unchanged. The reader is research instrumentation, not production C# or release qualification. No raw inventory or local game bytes are committed.

### Room, map and warp reconciliation

The 796 parsed streams correspond to 782 distinct bank/start/end spans. Ten alias groups account for 14 repeated entries; no nonidentical overlapping stream spans were detected in this set. This does not authorize reclaiming unused space or editing shared records in place.

All 800 entity-room slots are accounted for: 789 have primary room streams; eleven are explicitly unresolved/reserved candidates. The Indoor B FF candidate fails bounded stream parsing and contains one entity placement in the entity table. Ten further Color Dungeon candidates have empty entity records and all point to the same empty stream already referenced by Indoor A. They are not confirmed playable rooms. The seven alternate candidates are inventoried independently; selection conditions remain unverified.

All 397 warp records (131 overworld destination commands, 214 indoor commands, 52 side-view commands) resolve structurally to one of 348 distinct primary-room destinations under the reference map-group rule. Of these, 354 have a candidate reverse edge when variants and transition conditions are ignored; nine destination coordinates fall outside the editor's 160x128 room canvas. Do not equate either property with a broken/valid entrance: transition direction, arrival coordinates, side-view behavior, trigger, alternate selection and return path need contextual runtime evidence.

The native layout area has 13 blocks of 64 cells: 832 cells, 453 nonzero entries. All 453 nonzero entries map to a parsed primary room under the reference group mapping. Twelve blocks are nonempty; one is empty. Zero cells require contextual interpretation (empty versus room zero); the collapsed tower layout and Color Dungeon are separate map contexts. No layout block is counted as a distinct playable dungeon. Each layout block matches the corresponding numeric reference block's length and FNV-1a checksum. The first block also matches a full local byte signature. The local ROM engine references the layout table.

### Rewards, inventory, events and progression

The room reward tables contain 800 slots across overworld, Indoor A, Indoor B and Color Dungeon/special ranges (256/256/256/32). There are 24 distinct observed reward codes and 124 nonzero slots. Each of the four blocks matches the corresponding reference block's length and FNV-1a checksum after resolving its symbolic constants. Local code operands select the reward table and room/map group. This corroborates the structural table; zero is a valid reward code, so neither the nonzero count nor the number of slots is a chest count. The game may also grant rewards via scripts, boss handlers, NPCs and other state-dependent paths.

The indoor and special room event tables contain 544 slots: 167 nonzero, 31 distinct combined codes, 17 observed trigger values and seven observed effect values (including zero). Both blocks match reference length and FNV-1a checksum; native code references the event table. Inventory slots, rewards, collected item entities, trade sequence, song and instrument flags, dungeon keys/maps/compass/beak/boss-key flags, room status, boss defeat, story state, shop and ending state are distinct semantic domains. Record dependencies between native state reads/writes, event triggers, effects, dialogue and destination transitions; the complete state graph, acquisition conditions and persistent-save semantics remain unresolved. No script-dependent quest is certified editable from table decoding alone.

### Dialogue

The earlier exploratory ambiguity was resolved for the pointer/bank tables: the v1.2 native dialogue routine selects the same bank and pointer/bank operands as the reference layout and masks the bank flags before reading. Both reference tables have 688 entries. All 688 local pointers are in bounds and lead to bounded terminators; 665 distinct bank/start pairs across five banks, 619 ordinary terminators and 69 choice terminators, 186 entries with the high flag bit set. This confirms structural table location and record coverage, not the complete character/control grammar, prompt behavior, caller graph, storage capacity or safe repacking. No dialogue text is included.

### Entity handler coverage

The dispatch and initialization tables contain 251 entries each, corroborated by the reference table lengths and native lookup operands. There are 249 non-null dispatch entries and two explicitly disabled null handlers (the reference also marks these null). Initialization has 238 banked and 13 home-bank references, all within their respective executable address ranges. There are 233 distinct dispatch bank/address pairs including the null pair. All 211 room-observed entity IDs are within the dispatch domain. The 40 unobserved IDs remain in inventory; absence from room data alone does not establish runtime-only status. Null handlers are disabled, while projectiles, effects, rewards, script actors and other runtime-generated entities require handler/call-site classification before offering them as placeable assets. Preserve the full 251-entry denominator and explicitly track unknown and unsupported roles.

### Authentic graphics: historical runtime corroboration

The native palette loader references six default object palettes (24 CGB color words). A representative enemy display-list signature was located uniquely in the v1.2 ROM; its native dispatch points to the handler and the data describes eight pair variants with palette/flip attributes. The reference renderer also applies runtime tile offsets, attributes and palette overrides, so a sheet or fixed static pair is not sufficient.

Two supplied historical SameBoy v1.0.5 save states were inspected read-only using the published [BESS specification](https://github.com/LIJI32/SameBoy/blob/master/BESS.md). Both contain CGB-E VRAM, object palettes and OAM with 8x16 sprites. The game title matches, but the BESS global checksum does not match the currently supplied original or generated ROM. Treat these captures as partial historical runtime corroboration, not an exact-build emulator comparison.

- All six default object palettes match the original ROM in both captures (12/12 comparisons).
- All seven nonempty room-slot sheets compared match their captured bank-zero VRAM ranges byte-for-byte (7/7).
- Six visible non-player OAM components using those slots and default palettes were reconstructed from original ROM tile data and palette words and compared with a separate decoder using captured VRAM and palette bytes. All six matched across 768 pixel positions, including transparency and recorded flips. Four visible components outside that slice were not evaluated.
- Runtime room candidates are A2 and Indoor B 2A3; this is not a new emulator run, screenshot-level comparison, complete entity reconstruction, exact build association or proof of authentic rendering for all contexts.

Use fresh exact-ROM captures for later full acceptance, including dynamic palette changes, animation, sprite tile offsets, 8x16 composition, VRAM bank, flipping, priority/overlap, side-view, multipart entities and alternate room states. Verify the canonical color-word output separately from emulator display correction. No captured graphics, game save states or raw palette values are published.

## Coverage and verification plan

Each domain has its own denominator; structural records do not imply maker-placeable assets. Record an explicit reason and dependency for every unresolved/unsupported entry; never silently drop one. The final maker catalog must reconcile the full native domain and all additional engine-discovered entries, including runtime-only records. Expand the denominator when further native structures or context variants are discovered.

| Domain | Structural denominator / evidence | Required verification before corresponding functional category acceptance |
| --- | --- | --- |
| Room storage and alternate states | 800 slot IDs accounted for; 789 primary streams, seven alternate candidates, eleven unresolved slots | Exhaustive pointer bounds, aliases, reserved slots, alternate selection, room templates; no-op byte equality; isolated changes do not modify unrelated records; explicit capacity and relocation constraints |
| Terrain and objects | 20,480 overworld cells; 2,598 observed metatile/context pairs; 19,002 object commands across parsed streams | Complete context/ID and macro footprint expansion, tile attributes/physics/collision and animation, visual compare with exact-revision SameBoy, place/replace/drag/copy/delete/undo; prove contextual valid placements and native round-trip |
| NPCs/enemies/bosses/runtime effects | 251 handlers, 800 entity slots, 1,752 placements, 691 entity/slot pairs | Classify every handler and spawn path, validate slot compatibility and dynamic graphics per context; test actual behavior, battle/progression triggers and runtime-only exclusions; no silent automatic slot replacements |
| Items/rewards | 800 reward slots, 24 observed codes; inventory namespace separate | Enumerate all acquisition paths and inventory/reward IDs, verify chest presence and script-based grants, item graphic/state, capacity and persistence; test reward, acquisition, consumption and save/reload |
| Buildings/entrances/warps | 397 warp commands, 348 candidate target rooms | Resolve entry/exit semantics, destination map/variant/coordinates, trigger, side-view and return route; test native transitions and invalid destinations; preserve unrelated edges |
| Interiors/dungeons | 533 primary indoor/color streams, 13 layout blocks, 544 event slots | Reconcile all map cells and contexts; verify room template/doors/stairs, side-view, dungeon event triggers/effects, keys, boss rooms and layout/alternate transitions |
| Dialogue/quests/progression | 688 dialogue entries, 544 event slots; additional state graph unresolved | Control-code grammar, prompts, encoding and repacking with bounds; trace call sites and reads/writes; test quest prerequisites, alternate branches, persistent state and reachable ending |
| Graphics and sound | 81 background contexts, 198 entity slot configs; partial historical runtime evidence; audio denominator not established | Verify each logical appearance against exact-version runtime state, raw CGB color and composed pixels; distinguish music/SFX, animation and state; no original content in repository or packages |

Verification order: (1) synthetic bounded parser/decoder fixtures and malformed inputs; (2) authorized local exact-ROM structural coverage and no-op checks; (3) exact-build SameBoy reference captures and visual/behavior tests; (4) valid/invalid editor operations and reversible command checks; (5) deterministic native output, IPS round-trip, checksums, preservation and capacity boundaries; (6) gameplay scenarios, progression, save/reload and milestone tests on original hardware. Track structural, rendering, editor-operation, native-integrity and gameplay evidence separately. A failure at a stage remains visible even if another stage passes.

The research inventory is a starting structural baseline across all scoped categories, not an exhaustive semantic catalog. Full logical object/appearance reconciliation, runtime classification, audio and progression graph discovery, exact-build visual/behavior validation and product-owned tests remain open. No category implementation is accepted. Seek explicit maintainer acceptance of the bounded WP-04 research deliverable and carry these obligations into the relevant functional category work; if the original complete semantic inventory exit criterion is retained for WP-04, continue research instead of closing it. No arbitrary allowlist or product scope reduction is proposed.

Full semantic and functional coverage remains tracked in [issue #14](https://github.com/Zeekroket/Zelda-Maker/issues/14). This obligation stays open independently of the proposed WP-04 structural research acceptance.

## R01-WP-02 independent production reader validation

2026-12-06 — R01-WP-02 accepted by maintainer. [#36](https://github.com/Zeekroket/Zelda-Maker/issues/36) closed; [PR #37](https://github.com/Zeekroket/Zelda-Maker/pull/37) squash merged at `ea3d45535b1413a3bff870a5dde6f0aba2d432e7`. Main tree verified as previous main plus exactly the eight reviewed files from head `7ea4ce1a1e8813a3af38471ad498b0f740fac372` (PR #35 documentation merged first). Local M8-Dev v0.2.3 PASS_LOCAL: 56/56 named assertions including 14 new native-reader assertions; three rejection exits and six build steps separately; exact clean source, integrity PASS, SDK 10.0.404, zero resolved NuGet packages. [Exact-head CI](https://github.com/Zeekroket/Zelda-Maker/actions/runs/47711378548) SUCCESS including unsigned packaging. Authorized local ROM probe PASS_LOCAL_ROM, all six named checks passed; 789 primary rooms, 18,739 non-warp object commands, 391 warps, 800 entity slots, 1,752 placements, 211 distinct observed IDs; deterministic read, modified-image rejection and unchanged source identity. Structured report and console reviewed, raw local ROM/binaries/logs not independently inspected. Cleanup BLOCKED again, [M8 #22](https://github.com/Zeekroket/M8/issues/22). Seven alternate candidates, eleven unresolved slots, storage/context reconciliation remain WP-03/#14; no native writes, rendering, gameplay, signing or release. #14/#28 remain open. Next R01-WP-03.

The local C# probe confirms that the historical Object commands column counts non-warp commands. Primary combined command totals are 6,515 / 5,822 / 6,432 / 361 = 19,130, comprising 18,739 non-warp commands and 391 warps. The seven alternate candidates and their historical counts are not independently revalidated by WP-02. Preserve distinct denominators and evidence boundaries.

## R01-WP-03 independent native inventory validation

2026-12-07 — R01-WP-03 accepted by maintainer. [#40](https://github.com/Zeekroket/Zelda-Maker/issues/40) closed; [PR #41](https://github.com/Zeekroket/Zelda-Maker/pull/41) squash merged at `916939afc184e56658fa48f005827d91184cf26b` after [PR #39](https://github.com/Zeekroket/Zelda-Maker/pull/39) (`b7496e1c59423d46f7405ed190f8c9da7456a512`). Combined main tree verified against both reviewed heads; only the seven reviewed implementation files added to the reconciled WP-02 documentation tree. Exact reviewed head `8c803b1eec7ca1f1cb44257f84aafa3139bd6f93`: local M8-Dev v0.2.4 PASS_LOCAL, clean source/integrity PASS, 75/75 named assertions (19 model checks), three separate rejection exits and six build steps successful, SDK 10.0.404, zero resolved NuGet packages, nine artifact manifest entries, unsigned. [Exact-head CI](https://github.com/Zeekroket/Zelda-Maker/actions/runs/47717308213) SUCCESS. Authorized local PASS_LOCAL_INVENTORY, 17/17 checks, deterministic schema-1 snapshot and unchanged original ROM identity. All historical structural counts reconciled after correcting revision-specific alternate, sprite and background table interpretations. Nominal 81 background contexts / 2,598 pairs; separately substituting room-07 candidate yields 82 / 2,611. Nine explicit gaps retained. Local structured report and console reviewed; raw ROM/binaries/logs not independently inspected. Cleanup BLOCKED after three attempts; [M8 #22](https://github.com/Zeekroket/M8/issues/22) remains open. Structural acceptance only: no runtime, authentic rendering, editing, gameplay, signing, release or distribution acceptance; #14/#28 remain open. Next R01-WP-04 — Authentic Game Boy Color Rendering.

| Domain | Validated structural evidence |
| --- | --- |
| Room slots and storage | 800 slots; 789 primary streams; seven alternate candidates; eleven unresolved slots; 782 distinct spans, ten alias groups, 14 repeated spans, zero nonidentical overlaps in the audited set |
| Objects and warps | 19,002 non-warp commands (18,739 primary, 263 alternate); 397 warps (391 primary, six alternate); 348 structural destinations; 354 candidate reverse edges; nine outside-canvas destinations |
| Entities and handlers | 1,752 placements, 211 observed IDs, 654 populated slots; 251 handlers, two null, 233 distinct dispatch pairs, 13 home-bank initializers |
| Layouts and rewards | 13 layouts, 832 cells, 453 nonzero resolved candidates; 800 reward slots, 24 codes, 124 nonzero |
| Events and dialogue | 544 event slots, 31 codes, 167 nonzero, 17 triggers, seven effects; 688 dialogue entries, 69 choices, 665 distinct starts, five banks, 186 flagged entries |
| Graphics contexts | 198 sprite configurations, 691 entity/context pairs; 20,480 overworld overlay cells, 239 IDs; 81 nominal background contexts, 2,598 metatile/context pairs; room-07 candidate substitution separately 82 / 2,611 |
| Object namespaces | 217 / 158 / 178 / 80 observed primary IDs by overworld / indoor A / indoor B / color-or-special group |

These are independently reproduced structural counts, not a complete logical asset inventory, runtime interpretation or rendering proof. Eleven unresolved slots, alternate selection semantics, special-case contexts, aliases/capacity, warp semantics and other tracked gaps remain explicit. No arbitrary allowlist or source-content publication. Runtime reference capture and authentic rendering are required in R01-WP-04.
