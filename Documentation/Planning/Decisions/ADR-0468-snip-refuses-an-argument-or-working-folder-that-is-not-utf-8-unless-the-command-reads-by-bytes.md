# ADR-0468: snip refuses an argument or working folder that is not UTF-8 unless the command reads by bytes

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-967)

## Context

A name on Linux is any bytes but `/` and NUL. .NET reads a byte of an argument that is not UTF-8 as U+FFFD, which a name can hold too, and works
out a relative path from a working folder read the same way. Measured in BL-964 with `d/bad` + `FF` beside `d/bad` + U+FFFD: `snip data -I` and
`tee` rewrote the second file, `snip disk -o` wrote over it, `snip view`, `json`, `csv` and `data` showed it, and in such a working folder they read and wrote the files of the folder
beside it. The upstreams work by the bytes.

## Decision

- **The `snip` executable refuses before the command runs,** off Windows: an argument that is not UTF-8, or a working folder whose path is not.
  It prints one line that says which and why, and exits with 2. Nothing is opened.
- **A command that reads by bytes is let through:** `disk`, `find` and `list` (ADR-0423, ADR-0454), and `duplicates`, which leaves out what it
  cannot vouch for itself (ADR-0447). A new command is refused until it is put on that list, so forgetting one cannot lose data.
- **A real U+FFFD is valid UTF-8 and passes.** `ProcessArguments` reads the command line's bytes to tell them apart. When it cannot, as without
  `/proc`, an argument that holds U+FFFD is refused: in doubt, nothing is done. `duplicates` again decides for itself.
- **`snip disk` checks its own file options** (`--config-file`, `--db`, `--ignore-from`, `--ignore-from-gitignore`, `--input-file`, `--log-file`,
  `--output-file`), because its roots and `-i` must pass. It looks at what the command line names before it reads any config file, and at what a
  config file names before it scans.

Every argument is refused, not only those that are paths: only each upstream's own parser knows which those are, and a path can stand in a
program's text, as in `put 'tee > ...'`. Making .NET open by bytes in every port was rejected for now: it is the better end, and a port that does it
takes its name off the check. Refusing only when a file of the U+FFFD name exists was rejected too: an output file need not exist yet.

## Consequences

- A value that is no path, such as a pattern or `--arg`, is refused where the upstream takes it. It is in `KnownDifferences.txt`.
- Full paths do not help in a working folder that is not UTF-8: one must run from another folder.
- The .NET API and the MCP server are not checked: their arguments are text already, but their working folder is the host program's.
- Names a command reads from a file, such as a list of files to work on, are not arguments and are not checked.
- `snip search` (BL-969) stays on the check until it opens every file by its bytes.
- On macOS nothing was measured by hand: its own disk format, APFS, refuses such names.
