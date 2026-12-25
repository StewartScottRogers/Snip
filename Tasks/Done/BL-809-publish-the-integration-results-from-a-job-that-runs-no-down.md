---
id: BL-809
title: Publish the Integration results from a job that runs no downloaded program
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/integration.yml, .github/integration/ConvertFrom-UntrustedIntegrationResult.ps1, Documentation/Planning/Decisions/ADR-0347-publish-integration-results-from-a-job-that-runs-no-downloaded-program.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-23
completed: 2026-12-25
---
# BL-809 — Publish the Integration results from a job that runs no downloaded program

## Goal

No job of the Integration tests workflow that runs a downloaded upstream program has a token that can write to the repository.

## Context

From BL-804. The `integration` job has `contents: write` for its last step, which commits `<platform>.json` and the badge to the `gource` branch. Since BL-804 the Linux job runs eight downloaded programs. Each one's SHA-256 is pinned, the checkout leaves no token in `.git/config` and only the publishing step is given one, but the steps share one machine and one user. A malicious program could still get the token on a push to `work/dark-factory`: through `GITHUB_ENV` or `GITHUB_PATH`, by changing `.github/integration/*.ps1` in the checkout before the publishing step runs them, or by reading the runner process's memory with `sudo`.

A separate job avoids that: `integration` gets `contents: read` and uploads its `integration.json` as an artifact, and a `publish` job with `contents: write` downloads it, checks that it is JSON of the expected shape (it is untrusted input) and commits it. `tested-tree` already has its own permissions. Each platform must still publish as soon as it is done, without waiting for macOS, whose runners can queue for hours. `ci.yml` already uses `actions/upload-artifact@v4`.

## Acceptance criteria

- [x] In the workflow the job that runs the tests has `contents: read`, and no step of it names a secret.
- [x] After a push to `work/dark-factory`, the `gource` branch holds the new Linux result while the macOS job of that run is still waiting or running.
- [x] A result file that is not the expected JSON is not published, shown by running the publishing commands locally.

## Notes

- `touches` widened to the new checking script, ADR-0347 and its index row; no other task in Doing names them.
- Design (ADR-0347): three pairs of jobs, `integration-<platform>` and `publish-<platform>`, that share their steps through YAML anchors. A job that needs a matrix waits for all of it, macOS included.
- Criterion 1: read from the parsed workflow. All three test jobs have `contents: read`, and none of their steps names a secret or a token.
- Criterion 3: the workflow's own check and publish commands were run against a throwaway bare repository. A good file, one with markup and shell characters in the names of failed tests, and one whose first push was refused were published. 38 bad artifacts were not (not JSON, wrong types and ranges, extra, missing and repeated fields, another platform, commit or run, a path or a second file in the zip, a zip bomb, over 1 MiB). The download command was run against a real artifact of this repository.
- Criterion 2 can be seen only on GitHub, after the push.
- 2026-12-24: **the publishing jobs had never run.** All three were skipped in runs 51605342217 (c11390b7) and, for Windows, 51629341130 (7e57939e), though the test jobs passed. Fixed in 1fe3ae71: each condition names its own test job. The cause is likely, not proven: `needs.*.result` seems to count the skipped `tested-tree` too. The next run shows whether it was that.
- 2026-12-25: it was. In run 51777823721 (243b8a7c, holds 1fe3ae71) 'Publish results (Linux)' ran and its step 'Publish results to the gource branch' was green at 12:11 UTC, while 'Integration tests (macos-latest)' was still queued. `integration/linux.json` on the `gource` branch names that run and commit. 'Publish results (Windows)' ran and passed too; macOS published in run 51772264009 (96982ff7).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ed7d59da 65cdd340 9c34f648.
- 2026-12-23: Doing -> Blocked. waiting for the first Integration run after commit 'ci(integration): publish the results from a job that runs no downloaded program' to publish its Linux result. An interactive session clears it: in that run 'Publish results (Linux)' has a green 'Publish results to the gource branch' step while 'Integration tests (macos-latest)' is queued or running, and integration/linux.json on the gource branch names that run in runUrl and its commit. The jobs stay green when a publishing step fails, so read the steps, not the job.
- 2026-12-24: Blocked -> Doing. Every publish job has been skipped since it was added: its condition is wrong Criteria at claim: ed7d59da 65cdd340 9c34f648.
- 2026-12-24: Doing -> Blocked. Waits for an Integration run on work/dark-factory at 1fe3ae71 or later: 'Publish results (Linux)' must run, not be skipped, with a green step 'Publish results to the gource branch' while the macOS job is queued or running, and integration/linux.json on the gource branch must name that run
- 2026-12-25: Blocked -> Doing. Criteria at claim: ed7d59da 65cdd340 9c34f648.
- 2026-12-25: Doing -> Done. Run 51777823721 published its Linux result while its macOS job was queued; every criterion is met.
