# ADR-0347 — Publish the Integration results from a job that runs no downloaded program

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation

## Context

The jobs of `.github/workflows/integration.yml` run the tests and also committed each platform's result and the badge to the `gource`
branch, so they had a token that can write to the repository. The Linux job runs eight downloaded upstream programs (ADR-0015). Their
hashes are pinned, but the steps of a job share one machine and one user, so a malicious program could have reached that token.

## Decision

- **The jobs that run the tests can only read** (`contents: read`), and none of their steps names a secret. Each uploads its
  `integration.json` as an artifact.
- **A `publish-<platform>` job on a fresh runner publishes it.** It alone has `contents: write`. It runs only scripts from its own
  checkout of the pushed commit, and uses no output, cache or summary of the test job.
- **The artifact is untrusted.** The job reads at most 1 MiB of it through GitHub's API rather than with `actions/download-artifact`,
  which would unpack whatever it holds onto the disk. `ConvertFrom-UntrustedIntegrationResult.ps1` reads the zip file in memory,
  accepts one file with exactly the expected fields, types and ranges, and writes a new file. The platform, commit, run URL and file
  name are the job's own values. The names of failed tests are the only free text: they are length-limited and written with HTML's
  special characters escaped, and are in no command, log, summary or badge.
- **Three pairs of jobs, not a matrix.** A job that needs a matrix job waits for every leg, so Linux's result would wait for macOS,
  whose runners can queue for hours. YAML anchors keep one copy of the steps.

Not chosen: a matrix that calls a reusable workflow holding both jobs also would not wait, but it must grant the write permission to the
whole call, puts the steps in a second file and renames the jobs. A `workflow_run` workflow starts only when all platforms are done.

## Consequences

Good: a malicious upstream program finds no token that can write to the repository. Bad: publishing waits for one more Linux runner.

What remains: such a program can still report false counts, and since a job can upload an artifact of any name to its own run, it can do so
for another platform too. Results show what the test machines said, not proof. Nothing may decide a release or a merge on the badge alone.
