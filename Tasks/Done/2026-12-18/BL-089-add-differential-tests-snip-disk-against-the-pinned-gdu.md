---
id: BL-089
title: Add differential tests: snip disk against the pinned gdu
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Conformance/Gdu, Snip.slnx, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/SystemScanFileSystemTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DirectoryScannerTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-089 — Add differential tests: snip disk against the pinned gdu

## Goal

Differential tests run snip disk and the pinned gdu 6.0.0 on the same fixtures and compare exit code, stdout and stderr byte for byte.

## Context

Model on Conformance/Fd/Snip.Conformance.Fd.IntegrationTests and the harness in Conformance/Harness; create Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests with the new-project skill and one line in Snip.slnx. Cases: the rows of Documentation/Product/Upstreams/Gdu.md's Listing and Errors tables. Pass --config-file pointing at an empty file to both, so the developer's own .gdu.yaml does not leak in. Avoid what depends on the platform: disk usage differs from apparent size on Linux and macOS (use -a), --top and --depth print absolute paths and errors print OS text (relative fixtures only, or a KnownDifferences.txt line, or per-platform tests). JSON export carries a timestamp: compare with -o only where the harness can mask it, or leave it to unit tests.

## Acceptance criteria

- [x] Snip.Conformance.Gdu.IntegrationTests exists, in Snip.slnx, every test carrying TestCategory Integration.
- [x] Each row of Gdu.md's Listing and Errors tables is a differential case and passes against the pinned gdu 6.0.0 (or is one line in KnownDifferences.txt with its reason).
- [x] With no pinned binary present, the cases end Inconclusive, as the Fd cases do.
- [x] dotnet build is clean and the fast tests are green.
## Notes

- 2026-12-18 (Claude sub-agent): 47 cases in GduDifferentialTests, all passing on Windows against the pinned
  gdu.exe 6.0.0. Every Listing and Errors row of Gdu.md is a case; the units rows (fixture u) and `-f` on a fixed
  export are added. Rows with `-a` run on every platform; the rows Gdu.md measured without `-a`, the OS-error-text
  rows and the missing `--config-file` warning run on Windows and Linux only (macOS unmeasured).
- Linux check: snip published for linux-x64 and gdu_linux_amd64 6.0.0 compared in WSL Ubuntu (ext4) by a scratch
  bash script over the same 37 command lines. It found a real bug: off Windows snip counted a directory's own
  apparent size as 4096, gdu 6.0.0 counts 0 (its `resolveDirStats` adds only the children's apparent sizes;
  only disk usage adds the directory's own). Fixed in SystemScanFileSystem.ApparentSizeOf, with its unit tests
  updated; afterwards 37 of 37 matched on Linux. `touches` widened to those three files: no task in Doing touches
  Original/Gdu.
- KnownDifferences.txt: `-I` with a pattern RE2 rejects (BL-130) and `-A` not yet ported (BL-282); neither is a
  row of Gdu.md's tables.
- --top/--depth/multiple roots/nested roots print absolute paths, which match because the harness runs both at
  the same path; `-i` gets the absolute path built from the fixture root.
- JSON export (timestamp) is left to unit tests, as the task allows.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: c645ea70 c520789c c43e016b afa6a2f6.
- 2026-12-18: Doing -> Done. snip disk is compared with the pinned gdu 6.0.0 on every Gdu.md Listing and Errors row (47 cases, Windows; -a rows on all platforms, the rest on Windows and Linux)
