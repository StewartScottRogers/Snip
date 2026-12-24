---
id: BL-809
title: Publish the Integration results from a job that runs no downloaded program
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/integration.yml]
requirement: none
created: 2026-12-23
completed:
---
# BL-809 — Publish the Integration results from a job that runs no downloaded program

## Goal

No job of the Integration tests workflow that runs a downloaded upstream program has a token that can write to the repository.

## Context

From BL-804. The `integration` job has `contents: write` for its last step, which commits `<platform>.json` and the badge to the `gource` branch. Since BL-804 the Linux job runs eight downloaded programs. Each one's SHA-256 is pinned, the checkout leaves no token in `.git/config` and only the publishing step is given one, but the steps share one machine and one user. A malicious program could still get the token on a push to `work/dark-factory`: through `GITHUB_ENV` or `GITHUB_PATH`, by changing `.github/integration/*.ps1` in the checkout before the publishing step runs them, or by reading the runner process's memory with `sudo`.

A separate job avoids that: `integration` gets `contents: read` and uploads its `integration.json` as an artifact, and a `publish` job with `contents: write` downloads it, checks that it is JSON of the expected shape (it is untrusted input) and commits it. `tested-tree` already has its own permissions. Each platform must still publish as soon as it is done, without waiting for macOS, whose runners can queue for hours. `ci.yml` already uses `actions/upload-artifact@v4`.

## Acceptance criteria

- [ ] In the workflow the job that runs the tests has `contents: read`, and no step of it names a secret.
- [ ] After a push to `work/dark-factory`, the `gource` branch holds the new Linux result while the macOS job of that run is still waiting or running.
- [ ] A result file that is not the expected JSON is not published, shown by running the publishing commands locally.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ed7d59da 65cdd340 9c34f648.
