# ADR-0196 — gdu's terminal UI is drawn by hand over a shared terminal device

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-276)

## Context

gdu 6.0.0 draws its UI with tview and tcell. The base class library has nothing like them, and Snip takes no
package. `snip fuzzy` already had what any full-screen program needs below its own drawing: the controlling terminal in
raw mode on Windows and Unix. It sat in `Snip.Fzf.Terminal`, which a gdu project may not reference (ADR-0004).

## Decision

- **The device is shared.** `ITerminalDevice`, its Windows and Unix implementations, `ProcessExitWatch` and
  `TerminalCellWidth` moved, unchanged in behaviour, from `Snip.Fzf.Terminal` to
  `Shared/TerminalDevices/Snip.TerminalDevices.UnitLibrary`, a shared layer in `Directory.Build.props`. What a port makes
  of the bytes - keys, frames, colours - stays in the port.
- **`Snip.Gdu.Tui` draws frames.** Each change draws a whole `ScreenBuffer`; `ScreenWriter` sends only the cells that
  differ from the last one. One loop on one thread reads keys, polls the scan and draws; only the scan runs beside it.
- **One key, one line.** A key with an action is a class in `Actions/` and one line in `KeyActionCatalogue.cs`
  (`merge=union`), so tasks can add keys side by side.
- **Nothing pretends to work.** A key gdu has and Snip does not yet says so in the header for two seconds, and the help
  marks it ` (not ported)`. `--mouse`, `--collapse-path`, `--change-cwd` and `--browse-parent-dirs` answer "not yet
  ported" (exit 2) when the UI would run; without the UI they stay accepted, as in gdu.

Texts, colours and layout were measured from the pinned gdu in a Windows pseudo-terminal, and the same keys were sent
to both programs.

## Known differences from gdu

- `--input-file` is read before the screen opens, so there is no "Reading analysis" box.
- The quit question leaves out gdu's Shift+E line until the export (`E`) is ported.
- A termination signal restores the terminal and then ends the process by the signal; gdu exits 0.
- (The footer's time filter and the config file's `style:` and `sorting:` were missing at first; ADR-0320 has the settings.)
- No automated test compares the two UIs: a differential test needs a pseudo-terminal, which is a task of its own.

## Consequences

A third interactive port starts from `Snip.TerminalDevices`. A change to it touches both `snip fuzzy` and `snip disk`,
so it is its own task.
