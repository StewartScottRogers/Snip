# Snip.Fzf.Finder.UnitLibrary

fzf's interactive finder: the event loop, the composed screen and how it ends (`Loop/`, `Output/`). Part of the fzf
port behind `snip fuzzy` (ADR-0161, `Documentation/Product/Upstreams/Fzf.md`, "Interactive finder"). `snip fuzzy`
does not start it yet; BL-383 wires it in.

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
  `FzfShell`, `IFzfProcessRunner` and `FzfSectionClicks`. `FzfFinderActivity` keeps the last key and the idle time.
  The variables come from `Display.Look` and `IFzfSettingsService`, so a command sees what actions changed.
- `FzfFinderRounds` is the body of `Terminal.Loop`: keys, pastes, resizes, timers, jump mode, then `focus`, a new search
  when the round asked for one, and a drawing. `FzfFinderRounds.Results.cs` is `UpdateList` and its events.
- `FzfTerminalReader` reads the next event only when the last is handled, so a command that borrows the terminal gets
  the keys typed after it. `FzfFinderSession.LendTerminalAsync` lends it and takes it back.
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
- A reload is `Candidates.BeginReload`, `Selection.BeginReload`, `Search.SearchAgain`, then `Feed.SwitchTo(source)`.
- Run an action list yourself through `Dispatcher`, then `Rounds.Follow` and `Rounds.FinishAsync`.

An action whose service no part provides throws `InvalidOperationException` and ends the finder: until BL-380 to
BL-382 land that is `execute`, `become`, `reload`, the preview, `change-*`, the mouse and `clear-screen`.

## Measured with fzf 0.76.0 (WSL, `script`, 2026-12-21)

- A key redraws the prompt at once and the list when its results come; there is no further delay. While candidates are
  read they are shown after 0, 10, 20 ... 100 ms (`FzfCandidateFeed`), and the first screen waits up to 20 ms
  (100 ms with `--tac`) for them (`FzfFinderDrawer`).
- `--disabled --bind 'result:put(r)'` never ends: each change of the query gives new results. So does this finder.
- `-1 -0 --print-query --expect=ctrl-t -q main` prints `main`, an empty line and the match; `-0` with no match prints the
  query and key lines and exits 1.
- On one row of three columns the prompt is `·`.

## Not here yet

- The `--raw` list (BL-382), a query cut at 1,000 runes (BL-413), and
  the percentage a long search shows.

## Tests

- `FinderRun` runs a finder on a scripted terminal, `ManualClock` and `ScriptedCandidates`. Wait with `SeesAsync`, which
  completes when a write makes the screen show the text, and with `Clock.ElapseAsync`; never sleep.
- `FzfFinderCapture` is fzf's own output for the fixed scenario; the finder's frame must equal it cell for cell.
