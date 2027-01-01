# Snip.StandardStreams.UnitLibrary

The process's standard streams for whatever runs in the `snip` process, without the `ESC[?1h ESC=` .NET's `Console` sends to
the terminal off Windows (ADR-0185). `ProcessStandardStreams` opens them; `DescriptorStream` is the stream, over an
`IStandardDescriptor` that tests fake; `UnixStandardDescriptor` is libc's `read` and `write`, `WindowsStandardDescriptor`
kernel32's `WriteFile`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- A shared layer: `Snip.Console` and the fzf port use it, and a mistake here breaks every command. Make a change its own task.
- When the program reading the pipe has gone, `OpenOutput` and `OpenError` drop what is written; every write to
  `OpenOutputReportingGoneReader` throws `OutputReaderGoneException` (ADR-0191). A descriptor always throws it, and
  `DescriptorStream` drops it or passes it on. Any other failed write is `OutputWriteFailedException` from that reporting stream, and
  is dropped by the others (ADR-0598).
- `MakeWindowsConsoleActOnEscapes` puts a `FirstEscapeWriter` over the console's writers, so that a Windows console acts on the first colour written.
  Only `Snip.Console` may call it. `WindowsConsoleMode` holds the only import of `SetConsoleMode` (ADR-0450).
- `FindStreamOf` gives the stream of the process under a writer, for bytes that must arrive as they are (ADR-0474); never one for a
  writer of the caller's own or for a Windows console.
- `TryHandToProgram` says whether a started program can be given the terminal under a writer in place of a pipe; only the writers
  `Snip.Console` notes with `NoteTerminalWriters` count (ADR-0506).
- `PathBytesOutput.Write` writes a name that is not UTF-8 with its own bytes to the process's output or error, and as valid text to any other writer
  (ADR-0454). `TakesBytes` tells which of the two a writer is (ADR-0467). Off Windows only text whose lone surrogates are `PathBytes`' may go through it.
- Never a `FileStream` on a standard descriptor: it keeps a file position of its own (ADR-0180).
- `MsysTerminal.IsWrittenToBy` tells whether a writer is over the process's own output and that is the pipe MSYS2, Git Bash or
  Cygwin gives as a terminal without ConPTY (ADR-0298). Every other question about a terminal is asked where it matters
  (`Console.IsOutputRedirected` writes nothing).
