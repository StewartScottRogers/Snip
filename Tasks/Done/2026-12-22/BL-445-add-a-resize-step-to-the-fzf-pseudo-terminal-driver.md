---
id: BL-445
title: Add a resize step to the fzf pseudo-terminal driver
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-384]
touches: [Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtySession.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyScript.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyDriverTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyDriver.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-21
---
# BL-445 — Add a resize step to the fzf pseudo-terminal driver

## Goal

A `PtyScript` can change the terminal's size while the program runs, and the final `ScreenFrame` has the new size.

## Context

BL-386's "resize mid-run" case needs it: BL-384 built `PtyDriver` for a fixed size, as its goal says. Setting the size of the pseudo-terminal's device (`stty rows R cols C < /dev/pts/N`, run beside the program) makes the kernel send `SIGWINCH` to the program's process group, so no signal is sent by hand; the device's path can come from the program's `/proc/<pid>/fd/2`. `AnsiScreen` has a fixed size, so `PtySession` starts a new one of the new size, on the alternate screen when the old one was. Measure with fzf 0.76.0 on Linux what it redraws, with and without `--height`, before deciding what the new screen starts with. WSL Ubuntu runs the tests: see BL-384's Notes.

## Acceptance criteria

- [x] `PtyDriverTests` has a test that resizes a running fzf 0.76.0 from 40x10 to 60x15 (Linux only, Inconclusive elsewhere and when `SNIP_UPSTREAM_FZF` is unset) and asserts the final frame's size, its prompt on the last row, exit 0 and the selected line.

## Notes

- `touches` gained `PtyDriver.cs`: only its doc comments, which said the size never changes. No other task in Doing touches it.
- Measured on fzf 0.76.0: a resize gives two synchronized updates. Full screen, the first is `ESC[H ESC[J`; with `--height` it moves up from the cursor and sends `ESC[J`. The second draws every row. So the new `AnsiScreen` keeps the old cells and cursor: a blank one would hide a program that fails to clear.
- Because the old cells stay, the step after `Resize` waits for text only the new size can show (the tests use the whole separator row).
- With `--height` fzf erases its lines when it exits. To compare an inline screen, end the script with fzf still open (a short `ExitTimeout`, so it is killed).

## Log

- 2026-12-21: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: e190a11d.
- 2026-12-21: Doing -> Done. PtyScript.Resize changes a running program's terminal size; fzf 0.76.0 redraws at 60x15 and 24x6, full screen and inline, in 40 repeated WSL runs with no failure.
