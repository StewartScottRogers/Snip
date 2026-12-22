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

- `-f`/`--filter` (`FzfFilterMode`): candidates from standard input, ranked matches to standard output, exit 0 (a match), 1 (no match) or 2 (an error). It works in every host.
- Anything else (`FzfFinderMode`) is the interactive finder of `Snip.Fzf.Finder`: this library only chooses the candidates (standard input, `FZF_DEFAULT_COMMAND`, the files) and the terminal, and turns failures into fzf's message and exit code 2. `FzfFinderHost` holds every seam.
- The finder runs only when `SnipInvocation.MayUseTerminal` is set, so the API and the MCP server cannot run commands through it (ADR-0185). `--listen` is refused (ADR-0161).
