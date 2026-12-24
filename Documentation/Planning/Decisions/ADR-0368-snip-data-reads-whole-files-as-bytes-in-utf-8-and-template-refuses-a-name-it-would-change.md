# ADR-0368: snip data reads whole files as UTF-8 with any mark kept, and template refuses a name it would change

- Status: Accepted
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
- **`template -t` refuses a name with U+FFFD in it**, with exit 1 and a message of snip's own. Otherwise a Latin-1 or UTF-16 file would give
  fields with changed names, and two names could become one, without a word. A name that really has U+FFFD is refused too, since the text
  no longer tells them apart. Bytes below the header line do not matter.
- **The file is still read when the verb is constructed, and whole.** Reading only the header, during the first parse, needs files that
  BL-661 is changing (BL-853).

## Consequences

- mlr reads the file twice, so a pipe (`-t <(echo a,b)`) is empty the second time and mlr stops with `EOF`. snip reads it once and works.
- A pipe that nobody writes to makes both wait. Ctrl+C ends snip; a cancelled MCP call does not end (BL-719).
- An endless file such as `/dev/zero` is held in memory without limit, as in mlr, and through the MCP server too (BL-818). So is
  a very large file, of which mlr reads only the header: with 3 GB and a 2 GB heap limit snip ended with `Out of memory.` (BL-853).
