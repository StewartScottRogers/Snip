# Snip.Console

The snip executable (native AOT), packed as the .NET tool Snippy.Snip with the command `snip`. Wiring only: process streams in, SnipCli.Run with CommandCatalogue.All, exit code out. It writes a Windows console as UTF-16 through `WindowsConsoleStreams`, never setting its code page (ADR-0485). It also has a Windows console act on the escapes of `CommandsWhoseEscapesAct` (ADR-0450). Off Windows, `UnreadableNames` refuses a command whose argument or working folder is not UTF-8 unless the command reads by bytes (ADR-0468). The .NET API and the MCP server refuse the same (ADR-0491); the list of commands that read by bytes is in `UnreadableNameRefusal` (`Shared/UnixPaths`): put a command on it only once it opens every file by its bytes.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

When standard output cannot be written, as on a full disk, `UnwritableOutput` gives each command its upstream's words and exit code (ADR-0598). A new command gets an entry there.
