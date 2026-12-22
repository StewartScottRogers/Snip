# Snip.Composition.UnitLibrary

Lists every Snip command in CommandCatalogue.cs, one line per command, so the hosts never name a port themselves. CommandCatalogue.cs is merge=union and in Tasks/SharedListFiles.txt: a lane adds its own line and two lanes never conflict. `AllWithReadOnlyDatabaseFiles` is the same list for the MCP server, whose `snip csv` never creates or changes a database file (ADR-0183).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
