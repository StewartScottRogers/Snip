---
id: BL-1026
title: Add a Tasks completed per day chart to the board page
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/board, .github/workflows/gource.yml]
requirement: none
created: 2026-12-30
completed: 2026-12-30
---
# BL-1026 — Add a Tasks completed per day chart to the board page

## Goal

The published task board page shows how many tasks were completed on each day.

## Context

ohreallymedia's broadcast of 2026-12-30 asks each repository with a board page for Curl's chart: see Curl's
`.github/board/site/index.html` (the `completed` section) and the `completed.json` step of its `.github/workflows/gource.yml`.

## Acceptance criteria

- [x] The page shows one bar per day, empty days included, with the total, the busiest day, hover details and a table.
- [x] `gource.yml` writes `completed.json` from Snip's own done tasks, archives included, and publishes it with the page.
- [x] The page, served locally with data counted from this board, shows the chart without console errors.

## Notes

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: b6b328db 47d92fa0 cfcdf9ec.
- 2026-12-30: Doing -> Done. The board page draws tasks completed per day from completed.json, which gource.yml publishes.
