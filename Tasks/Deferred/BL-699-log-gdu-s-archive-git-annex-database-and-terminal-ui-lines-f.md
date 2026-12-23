---
id: BL-699
title: Log gdu's archive, git-annex, database and terminal UI lines from snip disk --log-file
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-285]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/IScanLog.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduLogFile.cs, Original/Gdu/Snip.Gdu.UnitTests/GduLogFileTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-699 — Log gdu's archive, git-annex, database and terminal UI lines from snip disk --log-file

## Goal

snip disk --log-file holds every line the pinned gdu logs in the runs snip supports, or the documents name the line and why it is missing.

## Context

BL-285 (ADR-0279) logs the options, the settings, the directories scanned and what was ignored or unread. Not logged: `reading zip file` and `reading tar file` (pkg/analyze/entry.go), `reading git-annex key` (internal/annex/annex.go), the `--db` warnings (pkg/analyze/sqlite.go), and the terminal UI's `changing cwd`, `running trash command` and `rescanning`. gdu -x off Windows also logs `directory ignored, on another filesystem`, for a directory whose device differs from its parent's though it is no listed mount point (a btrfs subvolume, internal/common/filesystem.go); snip compares mount points only, so it scans such a directory. Found in the same comparison: snip reads a config file with an unknown escape in double quotes, which gdu ignores with `found unknown escape character`.

## Acceptance criteria

- [ ] snip disk -np -l - --archive-browsing --depth 2 over a file that is no zip but ends in .zip logs gdu's `reading zip file` line, times aside.
- [ ] snip disk --ai-help names no log line that is written, and every one that is not.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
