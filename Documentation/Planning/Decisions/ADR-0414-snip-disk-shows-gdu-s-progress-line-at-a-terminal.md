# ADR-0414: snip disk shows gdu's progress line at a terminal

- Status: Accepted
- Date: 2026-12-24
- Decided by Claude under Stewart's delegation (BL-730)

## Context

Without `-p`, gdu 6.0.0 shows at a terminal how far it is, and blanks that line before it prints anything else. This was measured on a
Linux pseudo-terminal and read in gdu's MIT source (`internal/stdout`, `internal/report`, `internal/session`).

| Work | The line, after what blanks it | Blanked by | When |
|---|---|---|---|
| a scan for a listing | `⠇ Scanning... Total items: 13,127 size: 24.0 KiB`, then `⠇ Calculating disk usage...` | `\r` and 100 spaces | at each 100 ms; blanked after every scan, also one too short for a line |
| a scan for `-o` | the same | `\r ESC[2K` | at each 100 ms; not blanked by itself |
| writing `-o` | `⠇ Writing output file...` | `\r ESC[2K`, also with `-c` | at once, and at each 100 ms |
| reading `-f` | `⠇ Reading analysis from file...` | `\r` and 40 spaces | at once, and at each 100 ms |
| `-d`, a listing from `-r`, one file as the only root, a root or `-f` file that is not there | none | | |

The items are the directories read and the files kept; the size is the files' disk usage alone; both start again at each root. The count
is bold red and the size's number bold yellow, under the rules of ADR-0294. `-u` takes the spinner `-\|/`. The size follows the listing's
options, but for `-o` neither `--no-prefix` nor `-k`.

## Decision

- `GduProgressLine` writes those bytes, and `SpinnerLine` writes a line at each tick of the injected clock, on a task of its own. The
  scan only counts, in `ScanTally`, and never waits for the terminal.
- Each line goes out in one write, and the writing has ended before the line is blanked. A scan that fails or is cancelled blanks a line
  it has shown, and writes nothing if it has shown none.
- The lines for reading and writing appear after 100 ms, or when the work is over if that is sooner. The bytes are gdu's.
- As in gdu, the roots are looked at and the `-f` file is opened before any work a line covers, so an error about them never follows a
  line, however slow the computer is (BL-957).
- **`-o -` shows no line.** At a terminal gdu writes `Writing output file...` into the export's first line, which is of no use to
  anybody. snip prints there what a pipe gets.
- Only the process's own standard output can be the terminal, so a pipe, a file, the .NET API and the MCP server get none of it.
- The line names no path, so BL-732 does not concern it.

## Consequences

- `GduTerminalDifferentialTests` compares both programs without `-p`, leaving out the lines that depend on how long a run took.
- With `--archive-browsing` an archive counts as one item, as snip opens archives after the walk; gdu counts what is in it.
- With `--db` the line says `Calculating disk usage...` while snip stores the scan; gdu stores while it scans.
- On a Windows console whose code page lacks braille the spinner shows as `?` (ADR-0141, BL-774); `-u` avoids it.
