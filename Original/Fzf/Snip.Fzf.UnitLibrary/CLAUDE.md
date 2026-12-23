# Snip.Fzf.UnitLibrary

`snip fuzzy`: the fzf port's command (https://github.com/junegunn/fzf). Wiring only: it composes the Fzf part libraries beside it and returns fzf's own exit codes. Packed as `Snippy.Fzf`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

fzf is under the MIT licence, confirmed from `LICENSE` at tag v0.76.0 (ADR-0003); the repository has no `NOTICE` file. fzf's source may therefore be read and translated; evidence in `Documentation/Product/Upstreams/Fzf.md`.

Whatever ships code derived from fzf must carry this notice, followed by the full permission text of fzf's `LICENSE`:

> The MIT License (MIT)
>
> Copyright (c) 2013-2026 Junegunn Choi

## Scope

Both of fzf's modes run: the headless filter and the interactive finder. What the finder was measured
to match, and where it differs, is in `Documentation/Product/Upstreams/Fzf.md`. This project chooses
the mode, gives the finder its seams and prints what it wrote; behaviour belongs in the parts.

Besides `Options`, `Query`, `Algorithm` and `Filter`, the finder is seven part libraries
(`Snip.Fzf.<Part>.UnitLibrary`, ADR-0161):

- `Terminal`: the `IFzfTerminal` seam, screen frames, input decoder, `AnsiScreen` and frame writer.
- `Session`: items, query editor, live matcher, cursor and marks.
- `Process`: child processes, shell choice and quoting, `FZF_*` variables, placeholders.
- `Source`: candidates from standard input, the directory walker, `FZF_DEFAULT_COMMAND` and `reload`.
- `Render`: theme, borders, layout and each section, painted from state into a frame.
- `Actions`: keymap, events, mouse and the actions `--bind` names.
- `Finder`: the event loop, preview, history, `execute`, `become` and how a run ends.

## Modes

- `-f`/`--filter` (`FzfFilterMode`): candidates from standard input, ranked matches to standard output, exit 0 (a match), 1 (no match) or 2 (an error).
- Without it (`FzfFinderMode`): the interactive finder of `Snip.Fzf.Finder`, exit 0, 1, 2 or 130, or the code of a `become` command.

## The finder's wiring

- `FzfFinderSystem` holds every seam of the machine. Tests use `ScriptedFinderSystem`; no test may open a real terminal, so never run `new FzfCommand()` without `-f` in one.
- `FzfFirstCandidates` chooses the source: standard input unless it is a terminal, then `FZF_DEFAULT_COMMAND`, then the walker. `start:reload` wins over all three, inside the finder.
- `FzfOnDemandTerminal` opens the terminal only when the finder shows itself, so `-1` and `-0` work without one and Ctrl-C ends a run still waiting for candidates.
- Only the `snip` executable reads this process's own standard input (`FzfTerminalInput.IsOfThisProcess`). The .NET API and the MCP server give a text and never get a terminal.
- No terminal: exit 2 and `inappropriate ioctl for device`, on Windows `The handle is invalid.` (measured, 2026-12-22). `--listen` and `--listen-unsafe`: exit 2 and `FzfFinderMode.ListenRefusal` (ADR-0161).
- The finder writes to memory and the run's own writers print it, so every host and a Windows console's encoding work as for `-f`.
- Through the MCP server no call writes a file, starts a program or opens a terminal (ADR-0213); the
  `Process`, `Finder` and `Shared/TerminalDevices` code asks `SideEffectGate`, not this project.
