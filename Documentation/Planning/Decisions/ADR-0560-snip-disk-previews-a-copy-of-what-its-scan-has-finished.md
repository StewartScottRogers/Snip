# ADR-0560: snip disk previews a copy of what its scan has finished

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation

## Context

gdu 6.0.0's Tab lists, during a scan, a copy of what was found: the root's files and the directories of it that are
complete (`pkg/analyze/parallel.go`, `internal/tui/preview.go`, MIT). Its `-f` shows a box while the export is read.
Snip's scanner builds its tree on several threads, gave a root its children only once the whole walk was over, and later
changes that tree in place (archives, shared usage, totals).

Measured from the pinned binary in a pseudo-terminal: the path is followed by `scanning… (preview, Tab to resume)`; while
the tree previewed is not the one listed before, its top has a `/..` row that leads nowhere; Enter and the right arrow
do nothing on it, and left there leaves the preview; the preview stays on the screen behind the progress box afterwards;
Q prints the directory previewed; the reading box starts on the eleventh row whatever the terminal's height.

## Decision

- `ScanFindings` (scanner) is told each item the root keeps as it is finished. A finished subtree is not changed until the
  walk is over, so `Copy` copies it without stopping the scan, and adds up the copy's totals. An ordinary scan has none and
  pays one test for null per entry.
- Two locks: the scan's threads add under one held for a moment; a copy holds the other, which the scan takes once, when
  the walk ends, before it changes the tree. Nothing waits for the UI while holding either.
- The preview (`Loading/ScanPreview`) has its own listing over the copy, so no key of the UI's listing reaches it: it moves,
  sorts, toggles columns and shows the help, and every other key except q, Q and Ctrl+C does nothing.
- The export is read beside the UI, under the reading box.

## Consequences

The preview shows nothing once the walk is over, shows archives as files and does not apply `--exclusive-size`, since that
work is done on the tree after the walk, where gdu does it during the walk. `KnownDifferences.txt` says so.

Tab was the last key of the help without an action, so the `(not ported)` mark and the header message of ADR-0196 are gone.
