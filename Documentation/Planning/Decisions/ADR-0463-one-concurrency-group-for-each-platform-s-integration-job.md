# ADR-0463 — One concurrency group for each platform's Integration job

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation

## Context

`.github/workflows/integration.yml` had one `concurrency` group for each branch, over the whole run, with `cancel-in-progress: false`.
On 2026-12-24 a macOS job waited more than seven hours for a machine, and no later push to `work/dark-factory` was tested on any
platform in that time.

## Decision

- **Each test job has its own group**, `integration-<platform>-<ref>`, and the workflow has none. GitHub lets one job of a group
  run and one wait; a newer one replaces the waiting one
  ([GitHub's documentation](https://docs.github.com/en/actions/concepts/workflows-and-actions/concurrency)).
- **A publishing job does not replace a newer run's result.** Runs now overlap, and GitHub does not guarantee the order in which
  waiting jobs start. So it reads the platform's file on `gource`, and publishes nothing when the run ID there is higher than its own.
  The push is without force, so a commit made between the read and the push refuses it, and the next try reads again.
- **A publishing job is skipped when its test job was cancelled.** A replaced job has uploaded nothing.
- **The publishing jobs have no group.** A group would cancel a waiting one and lose its result; the push without force already
  lets only one commit at a time land.
- **`gource.yml`'s render pushes with a lease** on the tip it read the carried-over files from. It pushed with `--force`, which
  could put older files back over ones committed meanwhile.
- **`tested-tree` skips a tree for an unfinished run only when its three test jobs are each running or have passed**, since a
  waiting job can now be replaced.

## Consequences

Good: a platform that waits holds up only itself. Bad: a run whose waiting job was replaced shows as cancelled, and `tested-tree`
skips less often. A waiting job of an older push can replace a newer push's when it reaches the group later; the next push tests
that platform again.
