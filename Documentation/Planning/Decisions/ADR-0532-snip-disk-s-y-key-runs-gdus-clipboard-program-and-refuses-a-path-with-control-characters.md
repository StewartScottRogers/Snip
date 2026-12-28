# ADR-0532: snip disk's y key runs gdu's clipboard program and refuses a path with control characters

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-542)

## Context

gdu 6.0.0's `y` copies the path of the row under the cursor, on the `/..` row the parent's, by running a program with the path on
its standard input and no newline after it: `clip` on Windows, `pbcopy` on macOS, elsewhere `xclip -selection clipboard`,
`xsel --clipboard --input` or `wl-copy`, the first that `PATH` has, with `wl-copy` first when `WAYLAND_DISPLAY` is set. It writes no
escape sequence to the terminal. The header then says ` Path copied to clipboard`; otherwise an error says
`Can't copy path to clipboard: no clipboard tool found` or `...: running clipboard command: <why>`. Measured on Linux with the pinned
binary under a pseudo-terminal and stand-in programs; Windows and macOS are taken from `internal/tui/clipboard.go` (MIT).

gdu copies a name as it is. A file name on Linux and macOS, or in an imported export, may hold line breaks and escape sequences:
pasted into a shell, what follows a line break runs, and `ESC [201~` ends a bracketed paste.

## Decision

- snip runs the same programs with the same arguments and input, found as Go finds them (`Snip.ProgramStart`), so one in the current
  directory is never started. The input is the path's bytes, so a name that is not UTF-8 arrives as it is.
- **A path with a control character is not copied.** The error is `Can't copy path to clipboard: the path has control characters`.
  This differs from gdu on purpose: a hostile name must not run anything.
- The program's output is read and thrown away, and only the program is waited for (`ChildProcessRequest.DiscardsOutput`): `xclip`
  leaves a process behind that holds the output open while it owns the clipboard.

## Consequences

- A path with a tab or a line break in it cannot be copied with `y`; `p` still prints it, with its control characters replaced.
- `clip` reads the bytes in the console's code page, so letters outside ASCII may arrive changed on Windows, as they do from gdu.
