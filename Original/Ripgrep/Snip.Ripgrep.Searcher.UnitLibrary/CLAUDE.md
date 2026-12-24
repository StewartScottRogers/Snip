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
