---
id: BL-028
title: Ship fd's MIT notice with every package and archive that holds the fd port
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-010]
touches: [Original/Fd/Snip.Fd.UnitLibrary/Snip.Fd.UnitLibrary.csproj, Original/Fd/Snip.Fd.UnitLibrary/LICENSE-fd-MIT.txt, Hosts/Snip/Snip.Console/Snip.Console.csproj, .github/workflows/release.yml]
requirement: none
created: 2026-12-16
completed:
---
# BL-028 — Ship fd's MIT notice with every package and archive that holds the fd port

## Goal

Every Snip package and release archive that holds code derived from fd also holds fd's MIT copyright and permission notice.

## Context

ADR-0003. fd's licence and the required notice: Original/Fd/Snip.Fd.UnitLibrary/CLAUDE.md (BL-001). Snip.Console.csproj declares the MIT licence but packs no third-party notice, and release.yml archives only the binary, LICENSE.txt and README.md. Take the text from `LICENSE-MIT` at tag v10.5.2 of https://github.com/sharkdp/fd.

## Acceptance criteria

- [ ] `Original/Fd/Snip.Fd.UnitLibrary/LICENSE-fd-MIT.txt` holds the text of fd's `LICENSE-MIT` at v10.5.2, word for word.
- [ ] `dotnet pack` of Snip.Fd.UnitLibrary and of Snip.Console each gives a .nupkg that holds `LICENSE-fd-MIT.txt`.
- [ ] The release archive step in `.github/workflows/release.yml` copies `LICENSE-fd-MIT.txt` into each archive.

## Notes

## Log

- 2026-12-16: Created.
