# Snip.Fd.UnitLibrary

`snip find`: the fd port's command (https://github.com/sharkdp/fd). Wiring only: it composes the Fd part libraries beside it and returns fd's own exit codes. Packed as `Snippy.Fd`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Help and version

`Help/` prints fd's own help and version (ADR-0338). `FdHelpContent` holds fd's words and is changed only to follow fd. When an option
is ported, take it off the "Not yet ported" list in `FdAiHelp`; a unit test compares that list with the parser.

## Names that are not UTF-8

Off Windows a name is bytes, held as `PathBytes` holds them (ADR-0454). Reach the disk only through `FdPathFiles` and the `UnixFd` classes:
a .NET file function would open the file whose name holds U+FFFD. Write a path with `PathBytesOutput`, or with `FdShownPath` where fd shows U+FFFD.

## Search paths with `..`

.NET drops `..` from a path's text, which off Windows can name another folder than the system reaches. The walk is given the real
path of such a search path and its results are written below the path as given (`FdWalkedRoot`, ADR-0489).

## Licence and attribution

fd is dual-licensed `MIT OR Apache-2.0`, confirmed from `LICENSE-MIT`, `LICENSE-APACHE` and `Cargo.toml` at tag v10.5.2 (ADR-0003). Snip takes it under MIT, so fd's source may be read and translated; evidence in `Documentation/Product/Upstreams/Fd.md`.

Whatever ships code derived from fd must carry this notice, followed by the full permission text of fd's `LICENSE-MIT`:

> MIT License
>
> Copyright (c) 2017-present The fd developers

## Base directory

`-C` never changes the process working directory, which may be a host program's: `FdBaseDirectory` gives its full path to whatever reads a relative path or starts a command (ADR-0502).
