# Zelda Maker

Zelda Maker is a standalone Windows editor for creating original adventures with native Nintendo ROM output. Its goal is to make retro adventure creation as intuitive as Super Mario Maker, without requiring knowledge of ROM addresses, tile IDs or sprite banks.

## Project status

**Roadmap 01 — Functional Game Boy Color Editor.** The maintainer approved the first functional increment on 2026-12-06; see the [roadmap](ROADMAP.md) for scope and progress. Roadmap 00 is closed (12/12 accepted): the WPF development foundation, unsigned CI, signed local installer/portable packaging and M8-Dev integration have been validated within their documented scope. See the [foundation acceptance record](docs/FOUNDATION-ACCEPTANCE.md) for evidence boundaries. The development build includes overworld graphics, searchable contextual assets and local visual draft project editing for the exact supported original ROM. Visual draft projects can be saved and reopened. Native development ROM/IPS output is implemented for guarded ordinary-cell substitutions, including native runs; full placement and gameplay qualification remain open. Build & Play can launch a user-configured existing local SameBoy executable. No downloadable release is available. Legacy v0.4.3.1 was a proof of concept, not the current product.

## Planned capabilities

- Visual world and dungeon editing with a unified catalog of authentic, correctly composed and colored ROM-derived assets.
- Place, replace, drag, remove, copy and undo through consistent controls.
- Complete support for terrain, objects, buildings, NPCs, enemies, bosses, items, entrances, dungeons, dialogue and quests.
- Local project management, reproducible native ROM builds and SameBoy Build & Play.

| Platform | Status |
| --- | --- |
| Game Boy / Game Boy Color — Link's Awakening DX v1.2 | First target |
| Super Nintendo — A Link to the Past | Future target |

## Local content and independent development

Users provide their own compatible, lawfully obtained ROM. Original ROMs, extracted game graphics and audio, user projects and generated ROMs remain local. No Nintendo ROMs or assets are included. Original input files must remain unchanged. No mandatory account, cloud service or AI, and no telemetry.

This is an unofficial independent project, not affiliated with or endorsed by Nintendo. The repository is public; a software license and public distribution decision are pending. Public visibility alone does not grant permission to reuse or redistribute the code or third-party content.

## Development

Windows with the pinned .NET 10 SDK (see `global.json`), Git and PowerShell is required for the foundation build. From a clean checkout run `./scripts/build.ps1`. The framework-dependent candidate and local evidence are isolated in a unique build-evidence directory. The shell opens without accessing ROMs or projects until the user explicitly selects an original ROM. The preview starts at A2, supports room and explicit animation-page selection and 1x–4x integer physical-pixel zoom. It displays raw CGB color expansion, not emulator display correction. See [release policy](RELEASE.md) for explicit signing and evidence requirements. No SDK installation or release occurs automatically. Local development packaging: see [installed and portable packaging](docs/PACKAGING.md). No downloadable release. Run `./scripts/test.ps1` for the unsigned product-owned regression checks; see [testing and CI](docs/TESTING.md) and [M8-Dev integration](docs/M8-DEV.md).

See the [product scope](docs/PRODUCT.md), [roadmap](ROADMAP.md), [legacy assessment](docs/LEGACY-ASSESSMENT.md), [architecture decision](docs/ARCHITECTURE.md), [contribution workflow](CONTRIBUTING.md), [signing and release policy](RELEASE.md), [changelog](CHANGELOG.md) and [handover](HANDOVER.md).

The project applies M8 development principles through the public, self-contained [contribution workflow](CONTRIBUTING.md). No commercial portfolio membership or release approval is implied.
