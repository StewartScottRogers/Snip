---
id: BL-614
title: Ship the licence notices of the code Snip is ported from with its packages and release archives
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [THIRD-PARTY-NOTICES.txt, .github/workflows/release.yml, Hosts/Snip/Snip.Console/Snip.Console.csproj, Hosts/Api/Snip.Api/Snip.Api.csproj, Hosts/Mcp/Snip.Mcp/Snip.Mcp.csproj, Hosts/Snip/Snip.Console.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-614 — Ship the licence notices of the code Snip is ported from with its packages and release archives

## Goal

Every Snip package and release archive carries the copyright and licence text of each piece of third-party code or data it holds.

## Context

Found by BL-304 on 2026-12-22. Ported and translated code comes under licences (MIT, BSD, PSF, Apache-2.0 and others) that ask for their notice to go with copies, binaries included. Today `release.yml` puts only `LICENSE.txt` (Snip's own MIT text) and `README.md` in each archive, and the three packages (`Snippy.Snip`, `Snippy.Snip.Api`, `Snippy.Snip.Mcp`) state MIT and pack no other notice. Every push to `master` remakes the public `preview` release, so this affects builds already published.

Sources of the list: `Documentation/Product/Upstreams/*.md` (ADR-0003 records each licence there), the ADRs on licences (0003, 0044, 0048, 0079, 0087), licence files kept beside translated code (for example `Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/Xls/xlrd-LICENSE.txt`), and bat's `Assets/Acknowledgements`, which `snip view --acknowledgements` already prints. Take each text from the licensed project at the pinned version, never from memory. eza is EUPL-1.2 and Snip.Eza holds none of its code (ADR-0003): say that and do not list it as included. SQLite is public domain.

## Acceptance criteria

- [ ] `THIRD-PARTY-NOTICES.txt` at the root names every upstream and every other project whose code or data Snip holds, each with its version, copyright line and full licence text, and says where each text came from.
- [ ] The three packages contain it, checked by listing the contents of a locally packed `.nupkg` of each.
- [ ] Every release archive contains it, by `release.yml`, and that workflow fails if the file is missing.
- [ ] A test fails when an upstream documented in `Documentation/Product/Upstreams` has no entry in the file, eza excepted by name.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: eb824b58 8134b9bd 41bc4706 0f8b52f6 afa6a2f6.
