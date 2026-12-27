# ADR-0473: snip search reads, writes and passes on the bytes of a name that is not UTF-8

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-969)

## Context

.NET reads a byte of a name that is not UTF-8 as U+FFFD, which a name can hold too. Measured on Linux (BL-964), `snip search` searched the
file beside the one it found, listed it twice under `--files-without-match`, and ran `--pre` on it. rg 16.0.0 works on bytes.

## Decision

On Linux and macOS `snip search` holds such a name as `PathBytes` does (ADR-0423), as `snip find` does (ADR-0454, ADR-0469):

- **It reads by bytes**: the walk, ignore files, search paths, the working folder, `-f`, `--in`, `--in0`, `--ignore-file`, `--pre`,
  `--hostname-bin`, paths in a configuration file, types, times, sizes and links.
- **It writes a path's bytes** in results, `--json` (as `bytes`) and hyperlinks. Messages hold U+FFFD, as rg's do.
- **It starts `--pre` and `-z` programs through `sh`** when the command line holds such a byte. `ByteKeepingCommandLine` moved from
  `Snip.Fd.Exec` to `Snip.ProgramStart`, so that both ports use it.
- **It refuses a pattern, glob, type or replacement that is not UTF-8** in rg's words, as rg does.
- **The `snip` executable lets `search` through** its check of such arguments and working folders (ADR-0468).

Rejected: leaving such files out with a warning, as `snip duplicates` once did (ADR-0447). rg searches them, and the bytes can be had.

`Snip.Walk` and `Snip.Ignore` are unchanged: the command gives them file systems of its own, as `snip find` does.

## Consequences

- `snip find` and `snip search` each have their own byte-reading walk, ignore-file and `stat` classes, much alike.
- The .NET API and the MCP server give and take text: a name that is not UTF-8 comes out with U+FFFD.
- An environment variable that is not UTF-8, such as `RIPGREP_CONFIG_PATH` or `HOME`, is still read as .NET reads it.
- On macOS nothing was measured: APFS refuses such names.
