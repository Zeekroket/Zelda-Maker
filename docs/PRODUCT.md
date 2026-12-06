# Product vision and scope — WP-01

## Approved direction (2026-12-05)

- Develop a standalone Windows application for creating complete new Zelda adventures, usable by the public subject to separate distribution approval. The original personal adventure remains a local project.
- Game Boy and Game Boy Color first, with Link's Awakening DX v1.2 as the first supported ROM. Generate native ROMs playable on original hardware. SNES and A Link to the Past are future targets.
- Build our own editor; no mandatory LALE dependency. Reuse verified legacy knowledge where appropriate. Preserve original ROMs and local projects.
- Super Mario Maker simplicity: visual, recognizable assets; place and replace in one action, drag, remove, copy, eyedropper, undo, Build & Play. Show technical controls only when needed.
- Complete support for terrain, objects, buildings, NPCs, enemies, bosses, items, entrances, dungeons, dialogue and quests. Functional category implementations target full coverage, not arbitrary allowlists; document and substantiate actual engine limits and unresolved assets instead of implying unsupported functionality. Distinguish user-placeable items from runtime effects and system entities without discarding either.
- Default editor overworld room A2 (maintainer preference); verify actual game boot location separately. A2 is not a claim about the engine's initial indoor room.
- A unified visual asset catalog with authentic ROM-derived artwork, correct composition and palettes; no misleading thumbnails. Keep original IDs and context available in advanced views.
- Local first, privacy first, standalone, deterministic, non-destructive. No cloud/account requirement, telemetry or mandatory AI. SameBoy external Build & Play is the current development workflow; physical hardware at important milestones. No sale or distribution of Nintendo content.
- Code signing from the first new application build; signing requires explicit authorization and verified evidence, separate from merge and release decisions.

## Public editor and local game content (2026-12-05)

The maintainer approved public repository visibility for the independent editor. The original personal adventure remains a separate local project. No Nintendo ROMs, extracted assets, music, sounds, generated ROMs, private projects, private signing keys or local test data may enter GitHub or distribution packages. License selection, third-party rights review, naming review and public distribution approval remain separate open decisions. Public visibility is not an open-source license or release approval.

## Product acceptance outcomes

A user can select a recognizable asset without knowing ROM addresses or IDs; place, replace, drag, remove and copy it with consistent controls; save and undo; build and play a native ROM. Visual previews and gameplay are independently checked. The full catalog is reconciled against the ROM and engine behavior, not just a count of IDs. A complete new adventure ultimately requires world, interiors, dungeons, progression, dialogue, quests, items, music, saves and an ending.

English active development documentation follows M8. UI language choices remain to be decided; C#/.NET 10 LTS/WPF was adopted under WP-03 on 2026-12-06 (see [architecture decision](ARCHITECTURE.md)); existing Dutch terminology is retained until reviewed.
