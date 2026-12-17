# Snip.Gdu.UnitLibrary

`snip disk`: the gdu port's command (https://github.com/dundee/gdu). Wiring only: it composes the Gdu part libraries beside it and returns gdu's own exit codes. Packed as `Snippy.Gdu`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

gdu is under the MIT licence, confirmed from `LICENSE.md` at tag v6.0.0 (ADR-0003); the repository has no `NOTICE` file. **The port may read gdu's source** (Go) and translate it to C#; evidence in `Documentation/Product/Upstreams/Gdu.md`.

Whatever ships code derived from gdu must carry this notice, followed by the full permission text of gdu's `LICENSE.md`:

> Copyright 2020-2021 Daniel Milde <daniel@milde.cz>

## Scope

The first port is gdu's non-interactive mode, which gdu itself uses when standard output is not a terminal: the listing, `--summarize`, `--top`, `--depth`, the scan filters and the JSON export and import. gdu exits 0 on success and 1 on every error (one stderr line starting `Error: `). The terminal UI, web UI, database storage and archive browsing are later work.
