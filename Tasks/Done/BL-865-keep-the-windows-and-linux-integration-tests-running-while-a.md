---
id: BL-865
title: Keep the Windows and Linux Integration tests running while a macOS job waits
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/integration.yml, .github/workflows/gource.yml, README.md, Documentation/Planning/Decisions/ADR-0463-one-concurrency-group-for-each-platform-s-integration-job.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-865 — Keep the Windows and Linux Integration tests running while a macOS job waits

## Goal

A macOS job that waits for a machine holds up only macOS jobs: the Windows and Linux Integration tests of later pushes to `work/dark-factory` run and publish their results.

## Context

On 2026-12-24 GitHub was short of macOS machines. Run 51500593115 (26aeb9c7) had passed on Windows and Linux by 03:48 UTC, and its macOS job was still waiting at 11:20. `integration.yml` has one `concurrency` group for each branch with `cancel-in-progress: false`, so no later push to the branch was tested in all that time, and the published results stayed those of 26aeb9c7. The merge candidates run on branches of their own and were tested as usual. BL-809's last criterion waits for the same thing.

One way to weigh first: a `concurrency` group for each platform's job instead of one for the whole run. Check in GitHub's documentation how job groups treat a waiting job when a newer one arrives. An older result must never replace a newer one on the `gource` branch, and the publishing jobs must still not push at the same time.

## Acceptance criteria

- [x] In runs on GitHub, a push's Windows and Linux jobs end and publish while an older push's macOS job still waits, with the run numbers under Notes.
- [x] No older result can replace a newer one on `gource`: Notes say what ensures it.
- [x] The permissions stay as BL-804 and BL-809 set them.

## Notes

- Decision: ADR-0463. One concurrency group for each platform's test job, none on the workflow. GitHub's documentation (Concurrency):
  one job of a group runs and one waits, a newer waiting one replaces the older, and order is not guaranteed.
- No older result replaces a newer one because: (1) a publishing job reads `integration/<platform>.json` from the branch it just
  cloned and publishes nothing when the run ID in its `runUrl` is higher than its own; (2) it pushes without force, so a commit made
  after that read refuses the push and the next try reads again; (3) `gource.yml`'s render, which force-pushes, now reads the files it
  carries over from the branch's tip commit and pushes with a lease on it. The Integration files also join its strict fetch, so a
  failed fetch no longer drops one. `gource.yml` was added to `touches` for this.
- Checked on this computer, with the workflow's own publish script against a local bare repository: older run refused, same run
  (a rerun) and newer run published. The lease refused a moved tip and accepted the current one.
- Permissions: the diff of both workflows changes no `permissions`, `persist-credentials` or secret, and no job gained a step or a role.
- `tested-tree` now skips for an unfinished run only when all three test jobs are running or have passed.
- Observed on GitHub, 2026-12-27 UTC: the macOS job of run 1332 (52030427939) waited for a machine from 00:17:50 to 01:03:54 and never
  ran a step. Run 1333 (52030820486, commit 7a69c265), a later push, ran Windows 00:26-00:36 and Linux 00:42-01:02, and published them
  at 00:36:41 and 01:03:39; `gource` then held run 1333's Linux result.
- So a job waiting for a machine holds its group: newer macOS jobs waited behind it and replaced one another, showing as cancelled.
- A replaced test job's publishing job ran and found nothing; it is now skipped. That condition was added after the runs above.
## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 1918678c deaf8ae0 4cd15d52.
- 2026-12-26: Doing -> Done. A platform whose Integration job waits for a machine no longer holds up the other platforms.
