---
id: BL-1027
title: Add a NuGet packages shipped per day chart to the board page
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/board, .github/workflows/gource.yml]
requirement: none
created: 2026-12-30
completed:
---
# BL-1027 — Add a NuGet packages shipped per day chart to the board page

## Goal

The published task board page shows, under the tasks chart, how many NuGet packages Snip shipped on each day.

## Context

ohreallymedia's broadcast of 2026-12-30: port it from Curl's `work/dark-factory` (`.github/board/Export-ShippedPackages.ps1`,
the `shipped` section of the board page and the `packages.json` step of `gource.yml`).

## Acceptance criteria

- [ ] The export script counts Snip's own packages from nuget.org by day, and its total agrees with what nuget.org lists.
- [ ] `gource.yml` writes `packages.json` and publishes it with the page.
- [ ] The page shows the chart under the tasks chart, locally and on the published board, without page errors.

## Notes

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: c004279b ca606469 dec1bb70.
