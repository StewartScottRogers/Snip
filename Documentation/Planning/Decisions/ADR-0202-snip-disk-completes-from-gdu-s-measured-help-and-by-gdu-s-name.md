# ADR-0202 — snip disk completes from gdu's measured help, and by gdu's name

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-283)

## Context

The scripts `snip disk completion <shell>` prints call `<program> __complete <words>`, cobra v1.10.2's hidden command.
It needs every flag's name, shorthand, kind and description, and each subcommand's description. The library already
held those texts once, in the measured help under `Assets/Help`.

## Decision

- **`GduCobraCommand` reads the flags and subcommands from the help assets.** No description is written twice, and the
  help is already in the order cobra visits flags. The three defaults pflag appends (`--ignore-dirs`, `--log-file`,
  `--web-open`) are cut off, because a completion does not show them.
- **Only what gdu can reach is ported.** gdu registers no completion functions, required flags, flag groups or file
  filters, so the directive is always 0 (default) or 4 (no file completion).
- **Messages and variables keep gdu's name**: `Subcommand 'gdu' does not support flag ...`,
  `GDU_COMPLETION_DESCRIPTIONS`. The bytes are the upstream's (ADR-0002).
- **An error is also appended to `BASH_COMP_DEBUG_FILE`** when that is set, as cobra does; a file that cannot be opened
  is ignored.

## Consequences

- The printed scripts register themselves for `gdu` and call the program typed on that line. They complete for a `gdu`
  that runs `snip disk`, such as an executable wrapper script; they do not complete `snip disk` typed as two words.
- cobra keeps one command under both names, so `__complete __completeNoDesc -` answers without descriptions. Snip does
  the same (measured).
