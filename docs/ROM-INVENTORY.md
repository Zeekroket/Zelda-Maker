# ROM and asset inventory — WP-04 research in progress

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

An exploratory dialogue-table probe using a v1.0 reference layout produced bounded terminated streams for 688 candidate entries, but other nearby bank-table offsets also passed superficial termination checks. This is **unverified** semantic/table-location evidence; no dialogue count is accepted yet. Validate against exact v1.2 engine references and control-code grammar rather than treating terminators as proof.

## Reference provenance

- [LADXR](https://github.com/daid/LADXR/tree/0bb22644660e55075f59cbd9275befa1154b187b) (MIT license; upstream README targets English v1.0). Consulted room-table definitions as research leads, not as authoritative v1.2 locations or imported implementation.
- [LADX-Disassembly](https://github.com/zladx/LADX-Disassembly/tree/2a5c2c0d6df93a54df81ae9e1fe28b5c2fd60d03): ROM map, room and map structures, chest/inventory distinction, dialogue pointers/bank flags, dungeon events and sprite palette references. No repository license declared in metadata. Reference only; do not copy disassembled game code, data, assets or texts into this project.
- [Game-engine documentation](https://github.com/zladx/LADX-Disassembly/wiki/Game-engine-documentation): room groups and map layouts.

No external code or game content copied into this report. Source and license review remains required before reuse. The next verification increment is native table and semantic reconciliation, not additional write capabilities. WP-04 remains open.
