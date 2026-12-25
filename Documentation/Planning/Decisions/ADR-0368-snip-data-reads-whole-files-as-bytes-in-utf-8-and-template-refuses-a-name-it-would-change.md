# ADR-0368: snip data reads whole files as UTF-8 with any mark kept, and template refuses a name it would change

- Status: Accepted; for `snip data`, bytes that are not UTF-8 are kept by ADR-0420
- Date: 2026-12-24
- Decided by Claude under Stewart's delegation (BL-674)

## Context

`MillerDiskFiles` read the file of `template -t`, `-s`, `--files`, `.mlrrc` and `put -f` with .NET's `File.ReadAllText`, which drops
a byte order mark and lets it pick UTF-16 or UTF-32. mlr 6.24.0 reads bytes. Measured on Windows and Linux:

| File | mlr |
|---|---|
| `template -t`, UTF-8 mark | the first name starts with U+FEFF, so it is another field; before a quote it is a parse error |
| `put -f`, `filter -f`, also of a folder | parse error, exit 1 |
| `-s` | the verb U+FEFF`--icsv` is not found, exit 1 |
| `--files` | the first file is not found, exit 1 |
| `.mlrrc` | parse error at line 1, exit 1 |
| UTF-16 with a mark | its bytes, zero bytes included, are the text |
| a folder | `read x: is a directory` (Windows: `Incorrect function.`), also for `.mlrrc`, though one that cannot be opened is passed over |

A program file that may not be read ended snip with an unhandled exception. snip decodes a byte that is not UTF-8 to U+FFFD
(BL-640). mlr keeps such a byte in a template name.

## Decision

- **Every whole file is decoded as UTF-8 and its mark kept**, though dropping it would often be kinder: a script gets mlr's answer.
- **Failures are worded as Go words them**, without the full path .NET adds. The texts are measured on Windows and Linux. Go's texts for
  macOS are the C library's in lower case, as on Linux, so the same rule gives them; that was not measured.
- **`template -t` refuses a name with a byte that is not UTF-8**, with exit 1 and a message of snip's own. Otherwise a Latin-1 or UTF-16
  file would give fields with changed names, and two names could become one, without a word. Bytes below the header line do not matter.
- **A verb's parser can open a file, and does so in both passes, as in mlr.** `VerbEntry.Parse` gets how to; a verb whose flags name no file
  has the parser it had. This replaces ADR-0258's rule that `template` reads its files when it is constructed, and `VerbSurroundings` no longer
  reads files. So a file that cannot be read is reported before a wrong flag or verb after it, and a pipe (`-t <(echo a,b)`), which is
  empty the second time, stops with `EOF`, both as in mlr.
- **`template` reads 4,096 bytes at a time and stops after the header**, as mlr does, so the size of the file does not matter.

## Consequences

- A pipe that nobody writes to makes both wait. Ctrl+C ends snip; a cancelled MCP call does not end (BL-719).
- A header that never ends (`-t /dev/zero`) is held in memory, as in mlr. At 2 GB of it, with 4 GB in use, snip stops with an error. `-s`, `--files`,
  `.mlrrc` and `put -f` read whole files, so there an endless one has no limit of its own. That also holds through the MCP server (BL-818).
