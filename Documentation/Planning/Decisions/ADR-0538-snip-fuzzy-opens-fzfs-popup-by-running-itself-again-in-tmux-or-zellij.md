# ADR-0538: snip fuzzy opens fzf's popup by running itself again in tmux or Zellij

Status: Accepted. Decided by Claude under Stewart's delegation (BL-525).

## Context

fzf 0.76.0 opens its finder in a popup when `--tmux` or `--popup` comes after any `--height` and `TMUX` or `ZELLIJ` is set. It
runs itself again there and passes the streams through named pipes (`src/proxy.go`, `src/tmux.go`, `src/zellij.go`, MIT).

## Decision

`snip` does the same: the `tmux display-popup` and `zellij run --floating` command lines and the script's words are fzf's, measured
on the pinned release with stand-ins for both programs.

- **Only the `snip` executable.** A popup opens only when the run reads this process's own standard input, and after
  `SideEffectGate` allows the program, so the .NET API and the MCP server never start one.
- **Everything is in one directory of the user's own** (`mkdtemp`, mode 0700; its files 0600), removed however the run ends, also
  on SIGHUP, SIGINT, SIGQUIT and SIGTERM (exit 128 and the signal's number). fzf leaves its files behind when a signal ends it.
- **Quoting.** Every word of the script from the arguments, the environment or a path is single-quoted. A variable whose name no
  shell takes is left out. An exported bash function is passed with `env` as a variable, so bash reads it with its own rules;
  fzf writes its text into the script as code.
- **The output is a plain file**, not a pipe: it is printed when the popup has closed, and nothing has to wait on a pipe's other end.
  Standard input, which may never end, goes through a pipe made with `mkfifo` and fed by `cat`.
- **`become`** is handed back as in fzf, by exit code 126 and a file beside the script (`--proxy-script`), and runs outside.
- **As fzf, measured:** a `tmux` or `zellij` that cannot be started ends the run with exit 0 and no message.

## Not as fzf

- On Windows the finder draws in the current terminal: the popup needs named pipes a shell can open.
- tmux 3.7's floating panes are not used; `display-popup` serves every version.
- `change-border-label` and `toggle-zoom` do not reach the popup's own border or size.
