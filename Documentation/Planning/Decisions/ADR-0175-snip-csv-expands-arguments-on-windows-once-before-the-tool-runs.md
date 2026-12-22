# ADR-0175 — snip csv expands arguments on Windows once, before the tool runs

- **Status:** Accepted
- **Date:** 2026-12-21
- **Decided by:** Claude under Stewart's delegation (BL-224)

## Context

Every csvkit 2.2.0 tool passes its arguments through `_expand_args` when `os.name == 'nt'`
(`csvkit/cli.py` lines 83-84 and 593-611): `os.path.expanduser`, `os.path.expandvars`, then
`glob(arg, recursive=True)`, because Windows shells leave wildcards to the program. ADR-0083 left it
to its own task. It rests on CPython's `ntpath`, `glob` and `fnmatch`, which ADR-0077 does not name.
Upstream does it in `CSVKitUtility.__init__`, which every tool runs.

## Decision

- `Snip.Csvkit.Arguments` translates what `_expand_args` calls from `Lib/ntpath.py`, `Lib/glob.py`
  and `Lib/fnmatch.py` at tag v3.14.11, ADR-0077's pin and licence (PSF License Version 2, confirmed
  from `LICENSE` at that tag). Windows path rules are plain text operations there, never
  `System.IO.Path`, so they give one answer on every host.
- `CsvkitCommand` expands the arguments once, after it has found the tool and before it runs it.
  The console, the .NET API and the MCP server all pass through it, so all three expand on Windows,
  as csvkit does when a program passes it `args`. A tool called directly as a library does not expand.
- Python matches a file name by compiling the pattern to a regular expression; the port matches it
  directly. 3.14.11's `fnmatch` escapes its output so that no pattern raises `re.error`, so the
  port has no counterpart to csvkit's `except re.error`.
- Matches keep the order the file system lists them in, as Python's do.

## Consequences

On Windows an argument meant literally can change, as it does in csvkit: `csvgrep -r "$name"` reads
the variable `name`, and `-m "*"` becomes the names in the current directory. Single quotes inside the
argument protect `%` and `$`, and stay in it.
