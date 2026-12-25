# ADR-0450: The snip executable makes a Windows console act on escapes at the first one written

- Status: Accepted
- Date: 2026-12-25
- Decided by Claude under Stewart's delegation (BL-728)

## Context

A Windows console window starts with output mode 3: it shows escape sequences as text. Windows Terminal starts with mode 7, in which
they act. Each command and its pinned upstream was run on 2026-12-25 in a console without a window whose mode was first set to 3, and
its screen and mode were read afterwards.

| Command | Colours before this decision | Upstream shows | Upstream leaves mode 7 |
|---|---|---|---|
| `find` | as text | colours | always, except when a path does not exist; also with `NO_COLOR`, `--color never` or output in a file |
| `search` | as text | colours | whenever standard output is the console, also without colour |
| `list` | as text | colours | only with colour on, or an error in the command line; then also with output in a file |
| `view` | colours | colours | always |
| `json` (`-C`) | as text | colours | whenever standard output is the console, but not for `--help` |
| `data` | as text | colours | whenever standard output is the console |
| `disk` | colours | colours | always; not measured with output in a file |
| `fuzzy` | none outside the finder | none | never (`--help`, `--version`, `--filter`) |

No upstream sets the mode back: not at its end, not after an error and not on Ctrl+C. duff and csvkit have no Windows release to
measure. eza shows its own hyperlinks as text when colour is off, because it leaves the mode alone.

## Decision

- **The executable does it, for every command, in one place.** `ProcessStandardStreams.MakeWindowsConsoleActOnEscapes` puts a
  `FirstEscapeWriter` over the console's writers. It turns the mode on just before the first control sequence (`ESC[`) is written,
  separately for standard output and standard error. No port has code for it, and one added later needs none.
- **No escape, no call.** With `NO_COLOR`, `--color never` or a redirected stream snip leaves the mode as it was, where most upstreams
  turn it on all the same. Nothing on the screen differs. Colours held by a file that is printed as it is, as by
  `snip view --color=never`, do count, because they act with the upstream too.
- **It is not set back**, as by the upstreams. When the console refuses the mode, the escapes are written all the same.
- Only for the commands whose upstream does it: `Program.CommandsWhoseEscapesAct`. A hyperlink alone does not count, as with eza.
- `snip view` still asks for itself, through the same code, before it starts a pager for coloured text and before it writes the
  terminal's title: a pager writes to the console directly, and finds the mode on as bat's does.
- `WindowsConsoleMode` holds the only import of `SetConsoleMode`. `Snip.TerminalDevices` sets the modes of a full-screen program
  through it, and still restores them.
- **The .NET API and the MCP server never do it.** They do not make the call, and their commands write to writers of their own.

## Consequences

- `WindowsConsoleColourTests` runs every command in such a console. `ConsoleModeTests`, `SnipClientConsoleModeTests` and
  `SnipMcpHostConsoleModeTests` hold the imports and the callers to this decision.
- A program that snip starts while it has written no colour finds the mode as it was, where the upstream had turned it on: one started
  by `snip data`'s `system`, or a pager under `--color=never`.
- `snip view` still sets a mode of its own for a moment while it asks the terminal for its colour scheme, also without colour, and restores it (ADR-0217).
- This replaces the copies of the call that ADR-0294 and ADR-0319 describe.
