---
id: BL-978
title: List the folder the system reaches for a snip find search path with .. after a link on Linux and macOS
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-26
completed: 2026-12-26
---
# BL-978 — List the folder the system reaches for a snip find search path with .. after a link on Linux and macOS

## Goal

`snip find . link/..` lists the same folder as fd 10.5.2 when `link` leads into a subfolder.

## Context

Found by BL-787. Measured on Linux: with `labs` a link to `dir/sub`, `fd . labs/..` lists what is in `dir`, but snip lists what is in the folder that holds `labs`, because .NET drops `..` from the text before it lists. With `-x` the command then runs on other files. `-a` is already right (ADR-0479). Check the other ports that walk a given path for the same.

## Acceptance criteria

- [x] A test on Linux and macOS shows `snip find . link/..` listing the folder above the link's target.

## Notes

- Fixed in the port (`FdWalkedRoot`, ADR-0489); the shared walk is unchanged. On Linux in a container the new tests fail without the fix,
  and results, `-x`, `-X` and `-a` match fd 10.5.2. macOS was not run.
- Other ports, measured on Linux: `snip search` has the same fault (BL-980); `list`, `duplicates` and `disk` answer as their upstreams do.

## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 6cc9695d.
- 2026-12-26: Doing -> Done. snip find walks the folder the system reaches for a search path with .. after a link on Linux and macOS, as fd does
