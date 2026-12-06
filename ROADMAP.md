# Roadmap 00 — Product & Technical Foundation

Status: open. Reset direction approved 2026-12-05. WP-01, WP-02, WP-03, WP-04 and WP-06 accepted on 2026-12-06 within their documented scope (5/12). WP-05 acceptance takes effect on explicit maintainer approval and merge of its UX contract (6/12); remaining work package and product gate acceptance is separate.

| ID | Work package | State | Exit criterion |
| --- | --- | --- | --- |
| WP-01 | Product Vision & Scope | Accepted — 2026-12-06 ([#1 / PR #2](https://github.com/Zeekroket/Zelda-Maker/pull/2)) | Explicit scope and acceptance outcomes |
| WP-02 | Legacy POC Assessment | Accepted — 2026-12-06 ([#5](https://github.com/Zeekroket/Zelda-Maker/issues/5)) | Inventory, bounded v0.4.3.1 snapshot baseline and reuse decisions accepted; original archive-chain proof remains unverified |
| WP-03 | Technology & Architecture | Accepted — 2026-12-06 — [#9](https://github.com/Zeekroket/Zelda-Maker/issues/9) | Compare alternatives; measured spike and maintainer decision |
| WP-04 | ROM Engine & Asset Research | Accepted — 2026-12-06 (structural baseline) — [#12](https://github.com/Zeekroket/Zelda-Maker/issues/12) | Versioned structural inventory and verification plan; full semantic/appearance coverage remains a separate explicit obligation |
| WP-05 | UX Design & Interaction Model | Reference prototype ready for review — [#15](https://github.com/Zeekroket/Zelda-Maker/issues/15) | Maker workflow, accessibility and reference prototype |
| WP-06 | Repository & Development Standards | Accepted — 2026-12-06 ([#3 / PR #4](https://github.com/Zeekroket/Zelda-Maker/pull/4)) | Independent public repo, issue/PR policy, authoritative roadmap and maintained README/About |
| WP-07 | Build & Code Signing | Policy draft / blocked locally | First actual signed Windows build and verification |
| WP-08 | Storage, Security & Dependencies | Draft / review | Data paths, inventory, threat and recovery plan |
| WP-09 | Automated Testing & CI | Open | Product-owned tests and exact-head CI |
| WP-10 | Installer & Portable Distribution | Open | Approved distribution model and actual artifact/upgrade tests |
| WP-11 | M8-Dev Integration | Open | Product-owned runner entry points and isolated evidence |
| WP-12 | Foundation Acceptance | Open | Explicit maintainer acceptance of foundation and remaining risks |

Accepted: [#1 / PR #2](https://github.com/Zeekroket/Zelda-Maker/pull/2) squash merged at `23d78caa9619f252786641405b4378b3da16147f`; issue closed and public About verified. [PR #4](https://github.com/Zeekroket/Zelda-Maker/pull/4) squash merged at `43c34692572d5a0afc69c0f778969301e4145606`; issue #3 closed. The maintainer accepted WP-01 and WP-06 on 2026-12-06. WP-02 accepted with the bounded installation snapshot as reference after [PR #8](https://github.com/Zeekroket/Zelda-Maker/pull/8), merged at `47ea8910b1ac7c811f7971bbbd26bd33f337e739`. WP-02 acceptance recorded by [PR #10](https://github.com/Zeekroket/Zelda-Maker/pull/10) and WP-03 architecture adoption by [PR #11](https://github.com/Zeekroket/Zelda-Maker/pull/11); both squash merged. WP-04 structural baseline accepted in [PR #13](https://github.com/Zeekroket/Zelda-Maker/pull/13), squash merged at `e80d312787acafafb7dc18ee645ec701198e7d0c`; #12 closed. Current: WP-05 [#15](https://github.com/Zeekroket/Zelda-Maker/issues/15), [UX contract and tested reference prototype](docs/UX-DESIGN.md). WP-05 requires explicit review and approval before acceptance/merge; then continue WP-07/08 foundation work. The original complete logical/semantic inventory and verification obligations are not considered passed by structural research; preserve them for all functional category acceptance, including unresolved roles, graphics, item/reward paths, progression and audio. License selection, CI, M8-Dev integration, production signing and distribution remain separate. No product quality gate or production build is accepted by the architecture spike. A new v0.1.0 is a future milestone, not an existing release. Preserve the legacy v0.4.3.1 archive separately.

Full semantic and functional coverage remains tracked in [issue #14](https://github.com/Zeekroket/Zelda-Maker/issues/14). This obligation stays open independently of the accepted WP-04 structural research baseline.
