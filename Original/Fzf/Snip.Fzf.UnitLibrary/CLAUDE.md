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

The first port is fzf's headless mode, `-f`/`--filter`: candidates from standard input, ranked matches to standard output, exit 0 (a match), 1 (no match) or 2 (an error). The interactive finder needs a terminal and is later work.
