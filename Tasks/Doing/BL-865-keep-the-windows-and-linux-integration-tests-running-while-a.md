---
id: BL-865
title: Keep the Windows and Linux Integration tests running while a macOS job waits
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/integration.yml]
requirement: none
created: 2026-12-24
completed:
---
# BL-865 — Keep the Windows and Linux Integration tests running while a macOS job waits

## Goal

A macOS job that waits for a machine holds up only macOS jobs: the Windows and Linux Integration tests of later pushes to `work/dark-factory` run and publish their results.

## Context

On 2026-12-24 GitHub was short of macOS machines. Run 51500593115 (26aeb9c7) had passed on Windows and Linux by 03:48 UTC, and its macOS job was still waiting at 11:20. `integration.yml` has one `concurrency` group for each branch with `cancel-in-progress: false`, so no later push to the branch was tested in all that time, and the published results stayed those of 26aeb9c7. The merge candidates run on branches of their own and were tested as usual. BL-809's last criterion waits for the same thing.

One way to weigh first: a `concurrency` group for each platform's job instead of one for the whole run. Check in GitHub's documentation how job groups treat a waiting job when a newer one arrives. An older result must never replace a newer one on the `gource` branch, and the publishing jobs must still not push at the same time.

## Acceptance criteria

- [ ] In runs on GitHub, a push's Windows and Linux jobs end and publish while an older push's macOS job still waits, with the run numbers under Notes.
- [ ] No older result can replace a newer one on `gource`: Notes say what ensures it.
- [ ] The permissions stay as BL-804 and BL-809 set them.

## Notes
## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 1918678c deaf8ae0 4cd15d52.
