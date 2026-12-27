# ADR-0454: snip disk and snip find write the bytes of a name that is not UTF-8

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-744)

## Context

A name on Linux is any bytes but NUL. `PathBytes` holds a byte that is not UTF-8 as a lone surrogate (ADR-0297, ADR-0423), but the hosts'
writers are UTF-8 and write U+FFFD for it, which is the name of another file. `snip find -0 | xargs -0 rm` could so remove a file that was
never found. `snip find` also read the disk through .NET, so it asked for the type, size, time and colour of the wrong file.

Measured on Linux with names beside others that hold a real U+FFFD:

- **fd 10.5.2** writes a name's bytes when its output is no terminal and has no colour, also with `-0`, `-a` and `--format`. At a terminal,
  with colour, with `--path-separator` but no `--format`, and in messages it writes U+FFFD, one for each character cut short. A link,
  directory or executable of such a name gets its colour, a plain file none. An argument other than a path that is not UTF-8 is
  refused: `error: invalid UTF-8 was detected in one or more arguments`, exit 2.
- **gdu 6.0.0** writes the bytes everywhere: listing, standard error, pipe and terminal. A log line quotes them (`path="/n/d\xff"`), an export holds
  one U+FFFD for each, and so do the lines printed after its terminal UI closes.

## Decision

- **A port asks for bytes one write at a time**, with `PathBytesOutput.Write(writer, text)` in `Snip.StandardStreams`. When the writer is over the
  process's own output or error, it flushes the writer and writes the bytes to the stream below. Any other writer, such as those the .NET API and
  the MCP server give, gets valid text with U+FFFD. On Windows, and for text without such a byte, it is an ordinary write.
- **`snip find` reads the disk by bytes off Windows**: the walk, ignore files, types, sizes, times, owners, links, the search paths and
  the working directory. `Snip.Walk` and `Snip.Ignore` are unchanged; the command gives them file systems of its own.
- **`snip find` refuses an argument that is not UTF-8 unless it is a search path**, as fd does. Reading it as U+FFFD would find the other file.
- **At a terminal nothing changes**: `snip find` writes fd's U+FFFD, and `snip disk` follows ADR-0415, which writes a byte 80 to 9F as `\x9b`.

Rejected: an encoder on every host's writer that turns such surrogates into bytes. `snip json` and others hold lone surrogates that are no
bytes and must be written as U+FFFD, and the API and MCP server would give invalid text.

## Consequences

- Another port opts in with one call, once it holds names by their bytes.
- `snip find` matches a pattern, `-e` and `-g` against the name's U+FFFD text, where fd matches bytes: `-e rs` finds `p` + `FF` + `.rs`,
  which fd does not. What is written is still the file's own name. It is in `KnownDifferences.txt`.
- `-x` and `-X` still hand a program .NET's text (BL-968).
- This replaces what ADR-0324 says of names that are not UTF-8.
- On macOS nothing was measured by hand: its own disk format, APFS, refuses such names.
