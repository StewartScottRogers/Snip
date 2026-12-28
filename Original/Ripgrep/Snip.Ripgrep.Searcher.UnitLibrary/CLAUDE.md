# Snip.Ripgrep.Searcher.UnitLibrary

Searching a file or stream: line handling, context lines, binary detection, encodings. Part of the ripgrep port behind `snip search`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

`LineSearcher` searches line by line through `LineSelection`, or as one text through `WholeTextSearch` when a match may cross lines
(ADR-0301).

`--stats` and `--json` print ripgrep's position, not the bytes read (ADR-0340). `LineReader` keeps, fills and grows its buffer as ripgrep's
does, and `LineSelection` moves the position in ripgrep's order: change neither without comparing the bytes searched with rg again.

## Side effects

Everything that writes a file or starts a program asks `SideEffectGate` (`Snip.SideEffects`) first, because the MCP server refuses
both (ADR-0213).

## Starting programs

`ExecutableResolver` finds a program in `PATH` on Windows, and `RipgrepProcessStart` makes the start of it on every system (ADR-0398).
On Windows the start is a `WindowsSpawnRequest`, the file apart from its command line, whose first word is the program as resolved
(ADR-0569), with an output pipe of 64 KiB as rg gives (ADR-0340). Never start a program with `Process`, or make a batch file's command line in
any other way: a part of a file's name could then run. Off Windows the start is a `UnixSpawnRequest`, with the file found and apart from it
the name as given (ADR-0563).

Under `-v` ripgrep's search through a buffer decides more than which lines have no match: `LineSelection` follows it past `-m`'s limit,
and `PassedOverMatch` under `--stop-on-nonmatch`. A `SearchEvent` also tells the printer what text ripgrep's matcher sees (ADR-0519).
