# ADR-0467: snip duplicates compares and lists names that are not UTF-8 by their bytes

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-963)

## Context

ADR-0447 left out a file whose name is not UTF-8, because its bytes could not be written. ADR-0454 has since decided how a port writes them.
duff 0.5.2 lists such a file like any other. A file reported under another's name can be deleted by a script though it is no copy.

## Decision

**A file is compared and listed by its bytes, but only where the bytes reach standard output.**

- Off Windows, names come by their bytes from all three sources: directories (`UnixFiles.NamesIn`), arguments (`ProcessArguments`, in the `snip`
  executable only) and standard input, which is read from the stream below the run's reader. `lstat`, `stat` and `open` are given those bytes.
- Names, the `-f` header and warnings are written with `PathBytesOutput`. At a terminal a byte 80 to 9F is written as `\x9B` (ADR-0415).
- **A writer of the caller's own, as the .NET API and the MCP server give, takes only text.** There the file is still left out, with ADR-0447's
  warning: written as text the byte would be U+FFFD, the name of the file beside it. `PathBytesOutput.TakesBytes` tells the two apart.
- **On Windows nothing changes.** A name with half a surrogate pair is left out.
- **A given name with U+FFFD is still left out** (ADR-0447). Its bytes may be a real U+FFFD, which duff reads, but snip cannot vouch for what wrote it.

## Consequences

- At the command line `snip duplicates` gives duff's bytes for names that are not UTF-8.
- Where the arguments' bytes cannot be read (no `/proc`), an argument arrives with U+FFFD and is left out, not taken for another file.
- This replaces ADR-0447's rule for names that are not valid Unicode where the output takes bytes; its other rules stand.
- On macOS nothing was measured: APFS refuses such names.
