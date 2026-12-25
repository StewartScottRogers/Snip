# ADR-0423: snip disk and snip list read a path argument by its bytes on Linux and macOS

- Status: Accepted
- Date: 2026-12-24
- Decided by Claude under Stewart's delegation (BL-745)

## Context

A path on Linux is any bytes but NUL. .NET gives a program its arguments as text, with U+FFFD for bytes that are not UTF-8, and turns
that back into the name of another file. So `snip disk` and `snip list` said that a path named `d` + `FF` was missing, or read the
one named with U+FFFD beside it. .NET gives the working directory the same way, and `snip list` also read every name below a directory so.

Measured on Linux with .NET 10, for `dotnet snip.dll`, `dotnet exec` with options, the framework-dependent `snip` and the native AOT `snip`:

- `/proc/self/cmdline` ends with exactly the arguments .NET gave, in their order, empty ones and ones with a line feed too. Only what stands
  before them differs (`dotnet`, its options, the dll).
- The runtimes do not write the same number of U+FFFD: for `ED B2 80` CoreCLR gives two, native AOT and `Encoding.UTF8` three.

eza 0.23.5 prints such a name with one U+FFFD for each character cut short, and in an error by its numbers: `"b\xFF.txt"`. With
`--absolute` or `--hyperlink` it prints the plain name, without a link. gdu 6.0.0 takes such a root and such an `-i` path by their bytes.

## Decision

- **The shared library `Snip.UnixPaths` holds what both ports need**: `PathBytes` (from `Snip.Gdu.Scanner`, unchanged: a byte that is not UTF-8
  is the lone surrogate 0xDC00 above it, ADR-0242 and ADR-0297), `UnixFiles` and `PathFiles` for directories, links, files and the working
  directory by their bytes, and `ProcessArguments`.
- **`ProcessArguments.WithBytesKept` reads the process's command line only in the `snip` executable**, off Windows, and only when an
  argument holds U+FFFD. For the .NET API and the MCP server the process's command line is not the call's, so they never look at it: the entry assembly must be `snip`.
- **It changes nothing unless both readings agree one to one.** The call's arguments must be all of the process's after the command's name,
  and each argument from the command's name on must read as .NET's text, a run of U+FFFD counted as one. When `/proc` is not mounted, or
  anything differs, the arguments stay as .NET gave them: a path not found is better than another file. An argument that is
  valid UTF-8, a real U+FFFD too, stays .NET's own string.
- **Only paths a port opens by their bytes are taken from that second reading**: the FILE arguments of `snip list`, and the roots and `-i` of
  `snip disk`. Every option is still read from .NET's text, so no byte can turn an argument into an option or the other way round.
- `snip list` reads directories, metadata, links and attributes by bytes off Windows. `EzaEntry.NameInDirectory` leads to the entry and
  `EzaEntry.Name` is what is shown.
- The git library of `snip list` still reads through .NET. An argument that is not UTF-8, and a path in a directory that is not, therefore count as in no repository, so
  that the repository of the directory beside it is never shown.

Passing the bytes through `SnipInvocation` was rejected: every host and port would see a changed interface for what two of them use.
Holding the surrogates in every command's arguments was rejected too: a port that does not know them would open the wrong file.

## Consequences

- `snip list --git` and `--git-repos` show no status for such an argument or a path in such a directory, where eza does, and `-I` with such bytes matches U+FFFD
  where eza refuses it. The other file options of `snip disk` (`-o`, `-f`, `--db`, `-l`, `-X`, `--config-file`) still take .NET's text.
- Any other port can opt in with one call, once it opens files by bytes.
- macOS reads its arguments through `_NSGetArgv`. That, and all of this on macOS, was not run on a Mac by hand; CI runs the unit tests there.
