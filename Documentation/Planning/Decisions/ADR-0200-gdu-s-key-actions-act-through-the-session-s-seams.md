# ADR-0200 — gdu's key actions act through the session's seams

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-534)

## Context

ADR-0196 gave each key of `snip disk`'s terminal UI a class and one line in `KeyActionCatalogue`. The keys still to
port need more than that offered: pages, questions, a text field, a child process on the terminal, a second scan, text
printed after quitting. Fifteen tasks adding those one by one would all change `TuiSession`, `GduTuiOptions`,
`GduTuiRun` and `GduAiHelp`, and so could not run side by side.

## Decision

- **`TuiSession`'s public members are the seams.** `OpenPage`, `Ask`, `ShowError`, `ShowMessage`, `Scan`, `RunBeside`,
  `GiveTerminalBackWhile`, `PrintAfterQuitting`, `GuardQuitting` and `StateOf` cover what gdu's remaining keys do. The
  library's `CLAUDE.md` says which to use for what.
- **A page says whether a key was its own.** One it does not take goes to the page below and at last to the listing. That
  gives gdu's own behaviour: over an error `s` still sorts and `q` quits; over a question neither does.
- **Actions hold no state.** One object serves every run, so an action's memory is `StateOf<T>()`, one per session.
- **Child processes are a seam** (`IChildProcesses` in `TuiMachine`). Programs are found as Go's `os/exec` finds them - in
  `PATH`, never in the current directory - and failures carry Go's text, because gdu shows it.
- **Every option of the UI is in `GduTuiOptions` now**, also those no key reads yet.
- **The keys in `snip --ai-help` come from `HelpLines`** through `GduTuiKeys`, so porting a key changes them by itself.

## Measured against gdu 6.0.0

- Ctrl+C in the listing prints nothing and leaves the progress indicator alone; with `--ctrl-c-quits` it quits as q does.
  Snip cleared the indicator in both cases and now follows gdu.
- The footer names the time filter, which ADR-0196 listed as a known difference; it no longer is one.
- The help marks keys an option disables ` (disabled)`, or ` (disabled/filter)` under a time filter.

## Known differences from gdu

- The text field does not select, undo or move by words.

## Consequences

A key task changes its own files and one line of the catalogue. A seam that turns out to be missing is a change to
`TuiSession`, and so a task of its own.
