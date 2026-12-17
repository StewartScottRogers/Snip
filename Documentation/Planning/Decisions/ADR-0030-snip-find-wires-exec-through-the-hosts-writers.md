# ADR-0030 — snip find runs -x/-X after the walk, with fd's paths, and decodes command output onto the host's writers

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation

## Context

BL-048 wires `Snip.Fd.Exec` (ADR-0022, ADR-0025) into `snip find`. Measured against the pinned fd 10.5.2
on Windows:

- Commands receive each path as fd builds it, with no `./` stripped: `./a.cs`, `./sub\b.cs`, `./sub` for a
  directory (no trailing separator), the absolute path with `-a`, and `sub\b.cs` for a search path `sub`.
- An `-X` command fd cannot build (`-X '{}'`, two placeholders) prints `error: <message>`, a blank line,
  `Usage: fd [OPTIONS] [pattern] [path]...` (always `fd`, even as `fd.exe`), a blank line and
  `For more information, try '--help'.`, exits 2, and does so before checking the search paths.
- `-x` and `-X` together are a clap conflict (exit 2), which the options parser already gives.
- No match runs nothing and exits 0; a failing or missing command makes fd exit 1.

`ProcessCommandLauncher` writes to `Stream`s; a `SnipInvocation` carries `TextWriter`s, which the API and
MCP hosts back with `StringWriter`s.

## Decision

- `FdSearch` builds the command templates first, then resolves the search paths as `--print0` does (keeping
  `./`), collects every match during the walk and then runs `FdExecRunner`: `-x` on `--threads` (default
  the logical CPU count) with each command's output written whole when more than one thread runs, `-X`
  with `--batch-size`.
- `TextWriterByteStream` decodes the commands' bytes as UTF-8 onto the invocation's writers, so every host
  receives them. Standard error goes through one synchronized writer shared by the launcher and the runner.
- The launcher is injected into `FdSearch` as a factory; units use a recording launcher and never start a
  process.

## Consequences

- Commands start only after the walk ends, where fd starts them as results arrive; the commands run and
  their exit code are the same, and snip's results come in name order as ADR-0024 already records.
- Output that is not UTF-8 is decoded with replacement characters before it reaches the host's writer, and
  the console host re-encodes it in the console's encoding; fd copies the bytes untouched.
