# ADR-0183 — fzf's finder runs only where the host lends its terminal

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-383)

## Context

`snip fuzzy` without `-f` now runs the interactive finder. The finder takes over the controlling terminal, whatever
standard input and output are, and runs commands through a shell: `--preview`, `execute`, `become`, `reload`,
`transform`, `--info-command` and `FZF_DEFAULT_COMMAND`. The .NET API and the MCP server run the same commands from
the same catalogue. Without a rule, an API call would take the console of the program that made it, and an MCP client
could run any shell command, with `--select-1 --bind 'start:reload(...)'` even where there is no terminal. Neither host
could do that through `snip fuzzy` before.

## Decision

- **`SnipInvocation.MayUseTerminal`**, false unless a host sets it, says whether a command may take the process's
  terminal. Only `Snip.Console` sets it. It is a statement by the host, not a guess from the streams: comparing them with
  `Console.In` and `Console.Out` breaks as soon as a host wraps them.
- **Without it the finder is refused whole**: no terminal is opened, no input is read, no file is listed and nothing is
  run, also for `--select-1` and `--exit-0`, which fzf can settle without a terminal. The answer is fzf's own for a process
  without one, exit code 2 and `inappropriate ioctl for device` on standard error (`The handle is invalid.` on Windows).
  `-f`, `--help`, `--version`, `--man` and the shell scripts work everywhere as before.
- **With it but with no terminal** (`setsid`, a service, CI) `snip fuzzy` does what fzf does: the same message when the finder
  has to show itself, and `--select-1` and `--exit-0` settle without it.
- **The message is fzf's constant, not the system's.** Snip opens `/dev/tty` where fzf falls back to its other streams, so the
  errors underneath differ.
- **Opening the terminal leaves its mode alone**, which changes ADR-0169: raw mode starts when the finder shows. `sleep 9 |
  snip fuzzy --sync` could otherwise not be ended with Ctrl-C, as nothing reads the keys yet.
- **`--listen` and `--listen-unsafe`** (ADR-0161) print `--listen is not supported: snip never opens a network port` and exit 2.
  `--no-listen` after them takes them back.
- **`--help` stays fzf's text byte for byte** (ADR-0002), so it still lists `--listen`; `snip --ai-help` says it is refused.

## Consequences

Measured on 2026-12-22 with the pinned fzf 0.76.0: on Linux under `setsid -w`, and on Windows in a process started with
`DETACHED_PROCESS`, exit code 2 and the messages above; `-1` and `-0` exit 0 and 1. A command that needs a terminal in a later port
asks `MayUseTerminal` too. An API caller who wants the finder starts the `snip` executable.
