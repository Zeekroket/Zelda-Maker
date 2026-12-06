# Maker UX and interaction contract — WP-05

Date: 2026-12-06. Candidate for maintainer acceptance. Scope: first supported Game Boy Color ROM, C#/.NET 10/WPF product, no production implementation in this work package. Preserve the full coverage obligation in [#14](https://github.com/Zeekroket/Zelda-Maker/issues/14).

## Simplest viable design

A single central room canvas, searchable visual asset catalog on the left, context and properties on the right, and prominent Save and Build & Play commands. Use familiar desktop controls, one tool set across asset categories and reversible logical commands. A separate native-table editor would expose unnecessary complexity; a game-engine editor or embedded emulator would introduce dependencies without a demonstrated requirement. Keep native diagnostics in an optional advanced view. The HTML reference is deliberately disposable and requires no production build or signing. It is not a change to the adopted WPF architecture.

## First use and room navigation

- First launch: choose New Project or Open Project. Select a local supported ROM when needed; validate its identity before access, with clear unsupported-revision and missing-file explanations. Do not copy or alter it implicitly. Choose a separate project location. No login, network service or mandatory asset download.
- Open the default overworld room A2 for a new project; restore the saved editing context for an existing project. A2 is an editor default, not a game boot-location claim.
- Navigate with adjacent-room controls and a direct room/map chooser; include overworld overview, interiors, dungeons, alternate states and side-view contexts when their verified data is available. Label current map, room and variant separately. Invalid or unresolved destinations do not replace the current valid view. Retain all project edits across room navigation.
- Show a pixel-preserving canvas based on native 160x128 room pixels for standard rooms. Use integer physical-pixel replication, appropriate native dimensions for other contexts, scroll/pan and optional grid. DPI changes must not blur native art or alter pointer mapping. UI text and controls scale independently from game pixels.

## Catalog and inspector

Visual categories: terrain, objects, buildings, characters/NPCs, enemies, bosses, items, entrances/warps, dungeon structures and their corresponding dialogue/quest/progression controls. Music and sound remain scoped product domains. Search by maker-facing name; filter by category and contextual availability. A category is not an arbitrary list of native IDs. Display only verified authentic artwork as authentic; show unresolved records with an honest placeholder, reason and evidence link. Distinguish runtime/system records from user-placeable assets in the advanced inventory. Do not silently hide coverage gaps. A context filter must be reversible and disclose why an asset cannot be placed.

Selecting an asset chooses placement; the inspector describes the selected asset or selected instance, logical footprint, context, constraints and relevant properties. Advanced diagnostics expose native identity, appearance binding and evidence status without requiring their use. Items/rewards, entrances and NPC dialogue use contextual property controls rather than conflating native namespaces. Preserve UI language resources separately from logic. Prototype labels are Dutch with existing Build & Play/Undo terminology; final default language and localization coverage are not established by this prototype.

## Interaction rules

| Action | Contract |
| --- | --- |
| Place / replace | Select an asset and click one target. Show the complete footprint, placement validity and replacement effect before committing; use one atomic undoable command. Terrain, object and entity semantics come from the adapter. Do not accidentally erase unrelated layers. Replacing more than one logical instance or changing dependent records requires an explicit reviewed operation, not silent collateral edits. |
| Select / drag | Select an existing logical object from any part of its footprint. Drag with a preserved anchor offset; preview at the candidate destination. Commit on valid release; invalid/outside release, Escape or cancelled drag preserves the original state. A no-op move is not a new edit. Support keyboard movement as an equivalent. |
| Remove | Delete the selected logical instance or use the remove tool. Preserve unrelated layers and show dependency consequences; terrain removal uses an explicitly defined fallback, not an arbitrary destructive byte write. |
| Copy / eyedropper | Copy selects the logical definition and appropriate instance properties for a new placement, without duplicating unique IDs or stale native references. Eyedropper selects the actual contextual asset from the canvas. Invalid copies are rejected or explained. |
| Undo / redo | Single project-level history of atomic commands; restore all affected records, layers and dependencies. Undo can return to the affected room and focus. New edits invalidate redo; navigation and failed/no-op edits do not create history entries. |
| Context failures | Provide a visible reason, affected footprint and accessible status; maintain selection and existing project state. Unverified native behavior is not offered as verified support. |

Proposed shortcuts: P place, V select, I eyedropper, D remove, Delete remove selected object, Ctrl+C copy, Ctrl+Z undo, Ctrl+Y/Ctrl+Shift+Z redo, arrows move canvas focus, Shift+arrows move selected object, Enter activate focused cell, Escape cancel. Do not intercept text-input shortcuts or interfere with modal dialogs. Selection, drag and footprint warnings should also be usable without relying on color or mouse.

## Persistence and Build & Play

Show project name and dirty state; Save stages and validates project data, commits atomically and updates the saved baseline only after verified success. Save As creates a separate project; Open/New/Close with unsaved edits offers Save, Discard or Cancel. Recovery is separate from original files and must not silently overwrite an existing project. Failures retain the last good state and provide a clear reason and recovery action. Exact storage and recovery mechanics are WP-08.

Build & Play: snapshot current project state, validate supported ROM identity and all changed records, stage a new native ROM, verify deterministic output/checksums and source preservation, then launch the configured external SameBoy executable with safely passed arguments. Build cancellation/failure leaves source and last good output intact; no success until required checks pass. If emulator launch fails after a valid build, identify the valid output separately and offer a retry/configuration action. No emulator launch before a successful build. Native writes and gameplay verification remain category-specific under #14. No implicit signing, downloads, release or distribution.

## Accessibility contract and verification

Use standard WPF controls for toolbar, lists and dialogs where practical; expose names, roles, selection, enabled state, value and focus. The custom pixel canvas needs an appropriate UI Automation representation/automation peers so keyboard and assistive-technology users can reach and identify cells and logical assets. One tab stop enters the room grid; arrow keys navigate within it, focus remains visible, and Tab leaves it. Provide visible text and shape/pattern cues for validity, selection and errors, not color alone. Dialogs restore focus to the invoker. Support Windows text scaling, high contrast, keyboard-only workflow, accessible names/status announcements, and 100/125/150/200% DPI; test real monitor transitions. Verify Narrator/UI Automation, keyboard focus/order, contrast, zoom and equivalent non-pointer operations on the product. References: [WPF UI Automation of a custom control](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/ui-automation-of-a-wpf-custom-control), [WAI grid interaction pattern](https://www.w3.org/WAI/ARIA/apg/patterns/grid/). Browser ARIA is only reference-prototype evidence, not WPF conformance.

## Reference prototype and evidence

Local standalone HTML prototype (synthetic assets only): Zelda-Maker-WP05-UX-Reference.zip, SHA-256 `1cba35f362d28e50a114f8ff2632c75bf6fd74cf571e97e47b3fbd8c0022b49b`. HTML SHA-256 `3d83cf7c1be824d842cba8ce0b39118c75774eff8954f68080889bed3ba363f5`. Archive includes HTML, README, test runner, JSON evidence and screenshot; delivered to maintainer outside GitHub. No production source, original game content, private ROM or private project data in this PR. Keep the source archive with local research evidence. The HTML is a design instrument, not a shipped application.

Actual automated evidence: Chromium 144.0.7559.96 on Linux, Playwright. Direct file navigation was blocked by the test environment's browser policy. The identical HTML source was loaded into a blank page; the initial 22 checks passed, then visual review identified grid/preview visibility and structural accessibility improvements. Revised source: 25/25 PASS.

| Group | Verified representative behavior |
| --- | --- |
| Canvas and navigation | A2, 80 cells, eight accessible rows, one tab stop, keyboard movement/focus, room navigation preserves edits, integer zoom sizes and pixelated CSS |
| Editing | Direct placement, replacement, undo/redo, atomic footprint deletion and undo, copy and eyedropper, pointer drag and atomic undo, keyboard move/undo |
| Rejection and preview | Multiple overlap, out-of-bounds footprint, invalid water context, terrain invalidating existing object, invalid preview text/footprint, blocked unverified example |
| Catalog and output | Search and empty result, honest Build & Play demonstration, synthetic JSON export, zero uncaught browser errors and zero external network requests |

A screenshot was rendered and reviewed at 1366x900; no manual Windows, screen reader, real monitor-DPI transition or production WPF run performed for this prototype. WP-03 provides separate Windows WPF rendering/command and signing evidence. Prototype has a simple synthetic terrain/one foreground layer model, not native layer/warp semantics, project save/reopen, real ROM validation, first-launch UI, overview map, complete categories, full ghost artwork or actual Build & Play. The full contract above must guide production. The prototype exports synthetic JSON only; it does not mark a production project saved. Its synthetic blocked boss demonstrates the unresolved state, not an asset exclusion or implementation priority. No category is accepted by this representative test.

Maintainer review: open the local HTML, assess catalog/canvas/inspector and representative place/replace/drag/undo/copy/eyedropper/navigation. Confirm whether the workflow is suitable or identify desired changes. One combined acceptance and merge decision is required after review. Windows local-file opening and manual UX feedback remain pending; actual WPF product accessibility, native operations, full coverage, signing, production builds and release remain separate.
