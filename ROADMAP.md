# Roadmap 00 — Product & Technical Foundation

Status: open. Reset direction approved 2026-12-05. WP-01 and WP-06 accepted on 2026-12-06 within their documented scope (2/12); remaining work package and product gate acceptance is separate.

| ID | Work package | State | Exit criterion |
| --- | --- | --- | --- |
| WP-01 | Product Vision & Scope | Accepted — 2026-12-06 ([#1 / PR #2](https://github.com/Zeekroket/Zelda-Maker/pull/2)) | Explicit scope and acceptance outcomes |
| WP-02 | Legacy POC Assessment | Draft evidence available | Inventory, reproducible baseline and reuse decisions reviewed |
| WP-03 | Technology & Architecture | Proposed / spike pending | Compare alternatives; measured spike and maintainer decision |
| WP-04 | ROM Engine & Asset Research | Open | Complete versioned inventory and verification plan |
| WP-05 | UX Design & Interaction Model | Open | Maker workflow, accessibility and reference prototype |
| WP-06 | Repository & Development Standards | Accepted — 2026-12-06 ([#3 / PR #4](https://github.com/Zeekroket/Zelda-Maker/pull/4)) | Independent public repo, issue/PR policy, authoritative roadmap and maintained README/About |
| WP-07 | Build & Code Signing | Policy draft / blocked locally | First actual signed Windows build and verification |
| WP-08 | Storage, Security & Dependencies | Draft / review | Data paths, inventory, threat and recovery plan |
| WP-09 | Automated Testing & CI | Open | Product-owned tests and exact-head CI |
| WP-10 | Installer & Portable Distribution | Open | Approved distribution model and actual artifact/upgrade tests |
| WP-11 | M8-Dev Integration | Open | Product-owned runner entry points and isolated evidence |
| WP-12 | Foundation Acceptance | Open | Explicit maintainer acceptance of foundation and remaining risks |

Accepted: [#1 / PR #2](https://github.com/Zeekroket/Zelda-Maker/pull/2) squash merged at `23d78caa9619f252786641405b4378b3da16147f`; issue closed and public About verified. [PR #4](https://github.com/Zeekroket/Zelda-Maker/pull/4) squash merged at `43c34692572d5a0afc69c0f778969301e4145606`; issue #3 closed. The maintainer accepted WP-01 and WP-06 on 2026-12-06. Current: WP-02 [#5](https://github.com/Zeekroket/Zelda-Maker/issues/5), review retained legacy evidence and reuse decisions. License, architecture, CI, M8-Dev integration, signing and distribution remain separate. Next decision: WP-03 architecture spike, before selecting implementation stack. A new v0.1.0 is a future milestone, not an existing release. Preserve the legacy v0.4.3.1 archive separately.
