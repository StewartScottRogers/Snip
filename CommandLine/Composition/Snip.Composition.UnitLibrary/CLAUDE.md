# Snip.Composition.UnitLibrary

Lists every Snip command in CommandCatalogue.cs, one line per command, so the hosts never name a port themselves. CommandCatalogue.cs is merge=union and in Tasks/SharedListFiles.txt: a lane adds its own line and two lanes never conflict. Each line is a `DeferredSnipCommand` that gives the name itself and makes the port's command only when more is asked, so a run loads one port's libraries (ADR-0522); name no port's type outside its lambda, or a `csv`-like helper, or every run loads it again. `AllWithoutSideEffects` is the same list for the MCP server: each command wrapped in `SideEffectRefusingCommand`, so none writes a file, starts a program or opens the terminal (ADR-0213), and `snip csv` never changes a database file (ADR-0183). A command that gains a way to write or run something gets a case in `AllWithoutSideEffectsTests` and its option in `RefusedOptions`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
