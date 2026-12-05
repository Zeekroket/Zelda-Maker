# Product vision and scope — WP-01

## Approved direction (2026-12-05)

- Create a complete new Link's Awakening-style adventure for personal use, with a native Game Boy ROM and original hardware compatibility. A separate native SNES adventure remains a future goal.
- Build our own editor; no mandatory LALE dependency. Reuse verified legacy knowledge where appropriate. Preserve original ROMs and local projects.
- Mario Maker simplicity: visual, recognizable assets; place and replace in one action, drag, erase, eyedropper, undo, Build & Play. Show technical controls only when needed.
- Complete terrain, object, NPC, enemy, boss, item and entrance catalogs; document actual engine limits and unresolved assets instead of implying unsupported functionality. Distinguish user-placeable items from runtime effects and system entities without discarding either.
- Default editor overworld room A2 (maintainer preference); verify actual game boot location separately. A2 is not a claim about the engine's initial indoor room.
- Authentic ROM-derived GBC artwork, correct composition and palettes; no misleading thumbnails. Keep original IDs and context available in advanced views.
- Local first, privacy first, standalone, deterministic, non-destructive. No cloud/account requirement, telemetry or mandatory AI. SameBoy external Build & Play is the current development workflow; physical hardware at important milestones. No sale or distribution of Nintendo content.
- Code signing capability from the first new build; explicit signing/release decisions remain separate.

## Public editor and local game content (2026-12-05)

The maintainer approved public repository visibility for the independent editor. The original personal adventure remains a separate local project. No Nintendo ROMs, extracted assets, audio, generated ROMs or private projects may be published with the editor. License selection, third-party rights review, naming review and public distribution approval remain separate open decisions. Public visibility is not an open-source license or release approval.

## Product acceptance outcomes

A user can select a recognizable asset without knowing ROM addresses or IDs; place/replace/move it with consistent controls; save and undo; build and play a native ROM. Visual previews and gameplay are independently checked. The full catalog is reconciled against the ROM and engine behavior, not just a count of IDs. A complete new adventure ultimately requires world, interiors, dungeons, progression, dialogue, items, music, saves and an ending.

English active development documentation follows M8. UI language choices and application architecture remain to be decided; existing Dutch terminology is retained until reviewed.
