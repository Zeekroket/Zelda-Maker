# Development workflow

Zelda Maker adopts the applicable M8 development principles and governance. This public repository contains its own actionable rules; contributors do not need access to the private central repository. The maintainer reconciles changes to the shared standards through scoped PRs.

English active documentation and concise imperative commits. One focused issue, branch and PR per coherent change. Before implementation record goal, scope, simplest viable alternatives, trade-offs and approval needs. Reassess upon material new complexity, legal/security obligations or two failures; do not stack workarounds. Use exact source and artifact evidence; distinguish development, functional, acceptance and release. No automatic merges, signing, publishing or release. Explicit maintainer approval for every merge. Update roadmap/handover upon accepted milestones; preserve historical evidence.

Keep private ROMs, extracted assets, local projects, certificates, binaries, tools and private test evidence outside Git. Review third-party provenance and licensing before reuse. No hidden network use, forced updates or destructive migration. Integrate M8-Dev through product-owned entry points after the foundation is agreed.

Review the public README and GitHub About description/topics whenever product scope, supported platforms, installation, release status or licensing changes. Update affected documentation in the same scoped PR; track repository metadata changes separately when necessary. Use English, verified claims and actual release evidence. Review public diffs for protected content and private data; `.gitignore` is not a substitute for review.

## Planning and evidence

Read the current roadmap, handover, issue and intended source baseline before changes. Each roadmap is one sprint with stable work package IDs. Issues state Goal, Acceptance criteria and Out of scope. Use a dedicated branch and PR; never commit directly to main. Record the simplest viable alternative and why the chosen approach meets requirements. Obtain approval before changing scope, architecture, licensing or release policy. Reassess earlier if a simpler viable approach becomes apparent; two failures are an upper trigger, not permission to repeat a known mistake.

Use synthetic or authorized local fixtures and keep private evidence outside Git. Development evidence covers builds and relevant tests; functional evidence covers practical positive, negative, integrity and recovery checks; acceptance requires applicable regression on the exact clean commit, scope review, exact-head CI when available and explicit maintainer approval. Release evidence covers actual signed/distributed artifacts and is separate. Record unavailable checks as blocked or not run, not passed. A documentation-only change with no executable impact may use diff, link and consistency checks when no applicable product build exists; record the reason and review configured exact-head CI. Do not waive applicable tests or release gates.

## Quality gates

Record each applicable gate as passed, failed, blocked, not run or not applicable with rationale and evidence. No gate passes by inference.

| Gate | Required evidence |
| --- | --- |
| QG-01 Functional | Primary tasks, regression and output quality, including gameplay where applicable |
| QG-02 Integrity | Original ROM and project preservation; output and artifact verification |
| QG-03 Dependencies | Actual versions, source, digest, license, notices and distribution role |
| QG-04 Security | Privacy, import safety, provenance, signatures and patch handling |
| QG-05 Accessibility | Keyboard, screen reader, scaling, contrast, focus and localization |
| QG-06 Recovery | Undo, cancellation, retry, interruption and preservation |
| QG-07 Distribution | Actual installer/portable artifacts and upgrade paths |
| QG-08 Documentation | Help, version, supported scope, release notes, limits and license information |
| QG-09 Acceptance | Exact commit/artifact, local/CI/manual evidence, blocked checks and maintainer decision |

Use product-owned entry points for local M8-Dev integration; isolate runs and retain necessary evidence without relocating existing data. The runner is not a product runtime dependency. See [security and storage](SECURITY.md) and [release policy](RELEASE.md) for product-specific controls. Keep the roadmap and handover current upon accepted milestones; record user-visible changes in the changelog.
