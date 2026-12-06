# Roadmap 00 — Foundation acceptance record

Date: 2026-12-06. Review candidate under [WP-12 / #27](https://github.com/Zeekroket/Zelda-Maker/issues/27). This record takes effect as final foundation acceptance only after the remaining local tools merge is confirmed, exact-head CI succeeds and the maintainer explicitly approves and merges its PR. The foundation is not a functional ROM editor, a product acceptance or a release.

## Baseline and acceptance boundaries

Reviewed product main `24f8fd3934c7354d6b10b844867769852ef3ae27`, public repository About: standalone visual editor for creating native Game Boy adventures, local ROMs/assets, SNES support planned. GitHub reports zero releases and no declared software license. The tracked tree contains development code, scripts, installer recipe and documentation; no game ROM, extracted artwork/audio, generated ROM, private project, private signing key or binary package. No license, public binary distribution, naming/rights, migration or ecosystem governance change is authorized by this record.

| WP | Accepted foundation outcome | Evidence boundary |
| --- | --- | --- |
| 01 | Standalone Windows maker, Link's Awakening DX v1.2 first; complete native asset scope; SNES later | [#1 / PR #2](https://github.com/Zeekroket/Zelda-Maker/pull/2). No reduction of category scope or redistribution approval. |
| 02 | Bounded v0.4.3.1 legacy snapshot reference | [#5](https://github.com/Zeekroket/Zelda-Maker/issues/5), PRs #8/#10; eight independent checks PASS, older regression failed; original archive chain and historical test reports not independently qualified. |
| 03 | Adopted C#/.NET 10 LTS/WPF, independent editor core and native adapter, external SameBoy | [#9](https://github.com/Zeekroket/Zelda-Maker/issues/9), PR #11; first WPF 6/8, revised 17/17, ROM 10/10, six manual checks, signed spike. No full authentic rendering, accessibility or native gameplay pass. |
| 04 | Versioned structural ROM inventory, asset contract and verification plan | [#12](https://github.com/Zeekroket/Zelda-Maker/issues/12), PR #13; 12 synthetic checks, deterministic local inventory, partial historical graphics evidence. Full logical/appearance/engine coverage, 11 unresolved slots, seven alternate candidates, progression and audio remain #14. |
| 05 | Accepted maker interaction model and synthetic reference prototype | [#15](https://github.com/Zeekroket/Zelda-Maker/issues/15), PR #16; 25/25 browser checks, positive maintainer design review. No production WPF or individual Windows manual interaction qualification. |
| 06 | Independent public repository, product-owned governance and development standards | [#3](https://github.com/Zeekroket/Zelda-Maker/issues/3), PRs #4/#7. No open-source license implied by public visibility. |
| 07 | First product-owned signed Windows WPF shell | [#17](https://github.com/Zeekroket/Zelda-Maker/issues/17), PR #20; seven console PASS steps at `bf755ddc92cf5610e9241f4e77491e8aa10f69c5`; identical-tree merge `5353ad1df4843b5e96fbbebe843a042f214037f1`. Not a functional editor. |
| 08 | Local storage, security, dependency and recovery design | [#18](https://github.com/Zeekroket/Zelda-Maker/issues/18), PR #19. Design acceptance only; actual persistence, failure and full artifact qualification outstanding. |
| 09 | Product-owned unsigned regression and exact-head Windows CI | [#21](https://github.com/Zeekroket/Zelda-Maker/issues/21), PR #22; 6 build + 18 named regression checks PASS, exact head `bfd47fd132ac80159f3e02fc0e2e6bb583ba2948`, identical-tree merge `dd2086adeafbde5ab9a252b83eaeb56ec7f7675c`. |
| 10 | Local development installer and portable ZIP | [#23](https://github.com/Zeekroket/Zelda-Maker/issues/23), PR #24; CI 97 PASS lines, local signed run 74 PASS lines, both installer lifecycle PASS at `d0420127ffe5be504b6b2c5d2668856e200503af`; identical-tree merge `125af46cd2b0954fb1ca9730bc94f26137f7084c`. Same-version reinstall only, no cross-version upgrade or release. |
| 11 | M8-Dev v0.2.3 integration, product-owned single unsigned regression in isolated Git checkout | [#25](https://github.com/Zeekroket/Zelda-Maker/issues/25), PR #26; exact head `b141127341cc2d35c04d06ee334e48df9f7b1b55` CI SUCCESS and local PASS_SELFTEST/PASS_LOCAL (18 assertions, three rejection exits, six build steps separately). Identical-tree product merge `24f8fd3934c7354d6b10b844867769852ef3ae27`. Local tools commit `0eb30542b56fcc29d6e13ce505834474a7f928bf`; merge authorized, execution confirmation required for WP-12. Existing other product routes not rerun. |

All eleven work packages have explicit bounded maintainer acceptance and closed corresponding issues. The reviewed public history contains thirteen merged PRs; no release was published. Local console evidence was reviewed against the scripts; detailed private reports and signed binaries have not all been independently inspected. Do not equate reported PASS counts from different runs with a single suite or full product coverage. Earlier failure evidence remains recorded.

## Quality gate review

Foundation evidence is sufficient for its bounded purpose, subject to the remaining WP-12 approval. The right column is the actual full product/release gate status; no gate is passed merely because a plan exists.

| Gate | Foundation evidence | Product/release status |
| --- | --- | --- |
| QG-01 Functional | WPF shell, spike, UX prototype and regression verified within scope | NOT RUN — actual editor, native categories and end-to-end adventure not implemented |
| QG-02 Integrity | Read-only legacy/ROM research and isolated source/manifest/package checks | NOT RUN — actual project persistence, native build and full source/alias preservation |
| QG-03 Dependencies | Pinned SDK, zero resolved NuGet package libraries, selected compiler identity/signature/hash, framework-dependent design | BLOCKED — actual release payload inventory, complete provenance, notices, rights and current advisory review |
| QG-04 Security | Threat model, explicit signing, rejection tests and folder-mode guards | NOT RUN — production input/path/security/recovery validation; external trust and update controls not qualified |
| QG-05 Accessibility | UX keyboard contract, synthetic browser interactions and WPF pixel spike | NOT RUN — real production keyboard/UI Automation/Narrator, contrast, language and DPI transitions |
| QG-06 Recovery | Design contract, synthetic rejection and installer unrelated-file preservation | NOT RUN — actual persistence, interruption, cancellation, disk/permission, concurrency and recovery |
| QG-07 Distribution | Unsigned CI and local signed development installer/portable lifecycle | BLOCKED — actual release artifacts, cross-version upgrade/downgrade, missing runtime, external trust and public distribution approval |
| QG-08 Documentation | Product contracts, README/About, roadmap, handover and unreleased changelog | NOT RUN — release-specific help, limitations, license/notices and final version review |
| QG-09 Acceptance | Exact-head foundation evidence and individual bounded decisions | BLOCKED — full product/release acceptance is separate; WP-12 foundation decision pending |

## Remaining obligations and next direction

Keep [#14](https://github.com/Zeekroket/Zelda-Maker/issues/14) open for full logical asset, contextual appearance, native placement, progression, audio and gameplay reconciliation. Keep [#28](https://github.com/Zeekroket/Zelda-Maker/issues/28) open for cross-cutting product and release qualification, including dependency maintenance, actual storage/recovery, accessibility, upgrade and rights decisions. Neither issue is waived by Roadmap 00 closure. Preserve legacy v0.4.3.1 and private game content/evidence separately.

Proposed next roadmap: first functional Game Boy Color editor vertical slice, with exact ROM identity and read-only parsing, authentic contextual rendering, logical command/undo model, safe local project persistence and native build/play validation for explicitly scoped categories. No arbitrary allowlists or representation that partial category evidence equals complete support. Plan the actual scope, order, acceptance tests and dependencies in the next roadmap before implementation. SNES remains later. No new roadmap, v0.1.0 release, tag, public distribution, or license is approved by this foundation record.
