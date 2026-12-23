# ADR-0273: The rolling preview is published without a macOS build that got no runner

- Status: Accepted
- Date: 2026-12-23
- Decided by Stewart (BL-685); the details by Claude under Stewart's delegation
- Amends: ADR-0122, for the rolling `preview` only

## Context

`release.yml` remade the `preview` release only when all 21 of its build jobs passed. GitHub was short of macOS runners and
ended jobs it had never started ("The job was not acquired by Runner of type hosted"), so no merge after 2026-12-18 reached the
preview, and people kept downloading an old Snip on every platform because one Mac file was missing.

## Decision

On a push to `master`, the preview is published even when a macOS build job delivered nothing.

- `Test-ReleaseFiles.ps1 -AllowMissingMac` accepts the absence of all the files one macOS job uploads, and prints a NOTE for
  each. A job's files arriving in part, or any other file missing, still fails.
- It does not ask why a Mac job delivered nothing: one that failed is treated as one that never ran. The run shows as failed
  in both cases, and CI builds and tests on macOS separately.
- The release notes name the missing files. `SHA256SUMS` and `resources.json` list only what is there.
- Numbered releases, manual runs and pull requests need every job and every file, as before.

An older preview's Mac file is not carried over: it would sit beside newer files under one version and commit.

## Consequences

- A link to a missing Mac file answers 404 until a later merge, or a rerun of the failed jobs, builds it. `DOWNLOAD.md` and
  `install.sh` say so.
- The preview still waits for the Mac jobs to end, which took GitHub up to about 50 minutes on 2026-12-23.
- Rerunning an old run after a newer preview is out would put the older build back: rerun only the newest one.
