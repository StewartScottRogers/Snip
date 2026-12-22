---
id: BL-067
title: Add differential tests of snip search against ripgrep 16.0.0
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Conformance/Ripgrep, Snip.slnx, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-067 — Add differential tests of snip search against ripgrep 16.0.0

## Goal

Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests runs snip search and rg 16.0.0 on the same fixtures and compares exit code, stdout and stderr byte for byte.

## Context

The harness already finds rg through SNIP_UPSTREAM_RIPGREP (Set-DifferentialEnvironment.ps1). Model the project on Conformance/Fd. rg searches files in parallel, so pass -j1 or --sort path in cases with several files. A difference kept on purpose is one line in KnownDifferences.txt.

## Acceptance criteria

- [x] Snip.Conformance.Ripgrep.IntegrationTests is in Snip.slnx and holds a differential case for each row of the measured-behaviour and error tables in Documentation/Product/Upstreams/Ripgrep.md, each passing against rg 16.0.0 or listed in KnownDifferences.txt.
- [x] Cases whose output depends on the platform (path separator, OS error text) are pinned per platform or listed in KnownDifferences.txt.

## Notes

- 154 cases on each platform. Windows (rg.exe): 136 pass, 15 end Inconclusive as known differences and 3 are Unix cases. Linux (the musl release under WSL, with the Windows-built assemblies): the same but for the Windows cases.
- A case also names the exit code rg must give, so a command line both programs refuse by accident does not pass.
- A case without a path runs with the null device as standard input, through cmd.exe or sh, because ripgrep searches a pipe, which is all the harness gives.
- About 230 more command lines were compared by hand. What no task covered is filed as BL-491 (empty match at the end of a file), BL-492 (a pipe whose reader has gone: rg exits 1 on one thread, on Windows and Linux) and BL-493 (a file named nul).

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 3436cca0 5586b177.
- 2026-12-22: Doing -> Done. 154 differential cases run snip search against the pinned rg 16.0.0 on Windows and Linux; none fail, 15 are known differences with a task
