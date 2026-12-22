# Snip.Fzf.Finder.UnitLibrary

fzf's interactive finder: the event loop, the composed screen and how it ends (`Loop/`, `Output/`). Part of the fzf
port behind `snip fuzzy` (ADR-0161, `Documentation/Product/Upstreams/Fzf.md`, "Interactive finder").
`FzfFinderMode` in `Snip.Fzf.UnitLibrary` runs it.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Translated from fzf 0.76.0's `src/core.go` and `src/terminal.go` (MIT, ADR-0003); the pinned fzf 0.76.0 decides
  behaviour (ADR-0002). References only fzf's own parts, never another upstream (ADR-0004).
- It composes the Terminal, Source, Session, Actions, Process and Render parts and holds no rule one of them could hold.
- `FzfFinder.RunAsync(FzfFinderRequest, CancellationToken)` is the way in. The terminal, candidates, output, clock,
  environment, platform, process runner and search scheduler all come in the request.

## The loop

- `FzfFinderWork` is the one queue. Keys, candidates, results and timers post a step; `FzfFinderLoop` runs the steps
  one at a time and then draws, so nothing here needs a lock. Work on another thread comes back with `Post`.
- `FzfFinderSession` holds one run's state and provides the services the actions ask for (`Services`).
- `FzfFinderSession.ProvideCommandServices` gives every part what a command needs, before the parts attach:
  `FzfPlaceholderExpander`, `IFzfPlaceholderState`, `IFzfChildEnvironmentSource` (both read the state when asked),
  `FzfShell`, `IFzfProcessRunner`, `IFzfSettingsService`, `FzfPreviewPane` and `FzfSectionClicks`.
  `FzfFinderActivity` keeps the last key and the idle time. The variables come from `Display.Look` and `IFzfSettingsService`, so a command sees what actions changed.
- `FzfFinderRounds` is the body of `Terminal.Loop`: keys, pastes, resizes, timers, jump mode, then `focus`, a new search
  when the round asked for one, and a drawing. `FzfFinderRounds.Results.cs` is `UpdateList` and its events.
- `FzfTerminalReader` reads the next event only when the last is handled, so a command that borrows the terminal gets
  the keys typed after it. `FzfFinderSession.LendTerminalAsync` lends it and takes it back, whatever happens.
- `FzfFinderStart` decides when the finder shows itself (`--select-1`, `--exit-0`, `--sync`, `--height=~N`), and
  `FzfFinderEnding` keeps the first request to end it; `RequestEnd` ends it with something else, such as `become`.
- `wait`: `FzfFinderSearch.IsPending`, `Finish` and the results step do what the Actions library's CLAUDE.md asks. The loop
  drops mouse events while it waits, so a part never sees them; after 200 ms the counter shows `(..)`.

## Adding a group of services

Write one `FzfFinderPart` in your own folder and name it in the same file; the loop needs no change:

```csharp
[assembly: FzfFinderPart<FzfHistoryPart>]
```

- `Attach` provides your services (`session.Services.Provide<T>`, which replaces one already there).
- `Show` runs once the finder has the terminal and its size, before `start` is raised.
- `HandleAsync` sees each terminal event first; return true to keep it. `AfterRoundAsync` runs after every round.
- `Paint` draws over the finished frame, such as the preview in `layout.Preview`. `EndAsync` gets the exit code.
- `StopAsync` runs once however the finder ends, a failure included: end your child processes there, not in `EndAsync`,
  which a failure skips.
- Change how things look by setting `session.Display.Look` to a changed copy: it is laid out and drawn next.
- Other candidates are `Candidates.BeginReload`, then `Feed.SwitchTo(source)`; `Search.AwaitResults` makes `wait` wait for them.
- Run an action list yourself through `Dispatcher`, then `Rounds.Follow` and `Rounds.FinishAsync`.

An action whose service no part provides throws `InvalidOperationException` and ends the finder.

## Preview (`Preview/`, BL-380; measured in WSL, 2026-12-21)

- `FzfPreviewPart` provides the one `FzfPreviewWindow`, which owns `change-preview`, `change-preview-window` and the scrolling, also
  as `IFzfPreviewWindowSwitch` and `IFzfMousePreview`. `FzfPreviewPane` draws it.
- `FzfPreviewTrigger` runs the command again for another item, other marks or items, or another query when the command reads it.
  It is not run before the first results. A command that reads an item is not run when nothing matches: the preview is empty.
- One command runs at a time (`FzfPreviewRunner`), and only the last one asked for waits. A cancelled command is killed at once when
  its output is shown, otherwise after 500 ms, in which it may end by itself.
- Output so far is shown every 100 ms with a spinner, `Loading ..` over the old text after 500 ms without any. Standard error
  is joined to it and the exit code is not shown. `ESC[2J` starts the preview afresh.
- `StopAsync` kills the command without the 500 ms, waits for it and deletes its files.

## Settings (`Settings/`; measured under tmux, 2026-12-21 and 22)

- `FzfRunTimeSettings` is `IFzfSettingsService`, one per run. It keeps each value where the finder already reads it: the look, the
  candidates, the search and `FzfPreviewPane.Settings` (the preview label), so a change is drawn and commands see it.
- `FzfCandidates.Change` builds the items again under another `--header-lines` or `--with-nth`, and `FzfFinderSearch.Nth` searches
  other fields; call `Search.SearchAgain` after either.
- `FzfSettingsPart` also provides the display switches, the background transforms and `--info-command`, which replaces the counter
  through `FzfFinderDisplay.DescribeInfo`. `FzfScreenPart` is `clear-screen`, `bell` and `toggle-zoom`; `FzfMousePart` the mouse.

## Commands (`Execution/`, BL-381; measured in WSL, 2026-12-21)

- `execute` gets the terminal in its own mode and a screen of its own: the main screen, or under `--height` an empty
  alternate screen. The finder then takes both back and draws whole. A shell that cannot start is ignored.
- `execute-silent` writes nothing. After 1 s (`blockDuration`) the finder leaves raw mode, not the screen, so Ctrl-C ends the
  command and not the finder; keys typed meanwhile are handled after.
- `become` runs once the terminal is restored and the history written, and gives its exit code. A shell that cannot start is
  127 and `fzf (become): exec: "SHELL": ...` on standard error. It is a child, not an `exec` (ADR-0177).
- `reload` starts at the end of its round, only the last one asked for, and not when the round ends the finder. The old items stay
  until the first new one. The cursor keeps its position; with `--track --id-nth` it keeps its item. A new reload, `become` and
  the end of the finder kill the running one and wait for it (fzf leaves it running under `become`).
- `start:reload` (`FzfStartReload`) leaves the bindings and is the first source.

## Suspend and signals (`Suspend/`, `Signals/`)

- `ctrl-z` off Windows clears, gives the terminal back and stops the process group with `SIGTSTP`; `--height` stays on the main
  screen. `SIGCONT` takes the terminal again, whatever stopped the finder. `IFzfJobControl` is the seam.
- SIGTERM, SIGHUP and SIGINT end a shown finder with 130 (`IFzfEndSignals`), but not SIGINT while `session.Commands` runs a command.

## Measured with fzf 0.76.0 (WSL, `script`, 2026-12-21)

- A key redraws the prompt at once and the list when its results come; there is no further delay. While candidates are
  read they are shown after 0, 10, 20 ... 100 ms (`FzfCandidateFeed`), and the first screen waits up to 20 ms
  (100 ms with `--tac`) for them (`FzfFinderDrawer`).
- `-1 -0 --print-query --expect=ctrl-t -q main` prints `main`, an empty line and the match; `-0` with no match prints the
  query and key lines and exits 1.

## Not here yet

- A query cut at 1,000 runes (BL-413) and the percentage a long search shows (BL-463).

## Tests

- `FinderRun` runs a finder on a scripted terminal, `ManualClock` and `ScriptedCandidates`. Wait with `SeesAsync`, which
  completes when a write makes the screen show the text, and with `Clock.ElapseAsync`; never sleep.
- `FzfFinderCapture` is fzf's own output for the fixed scenario; the finder's frame must equal it cell for cell.
