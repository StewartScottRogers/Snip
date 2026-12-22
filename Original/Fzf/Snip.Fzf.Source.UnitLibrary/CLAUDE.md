# Snip.Fzf.Source.UnitLibrary

Where the interactive finder's candidates come from, tested without a terminal, a disk or a process: standard input
(`Reading/`), the directory walker (`Walking/`) and `FZF_DEFAULT_COMMAND` and `reload` (`Commands/`). Part of the fzf
port behind `snip fuzzy` (ADR-0161, `Documentation/Product/Upstreams/Fzf.md`, "Interactive finder").

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Translated from fzf 0.76.0 (MIT, ADR-0003); the pinned fzf 0.76.0 decides behaviour (ADR-0002). References only
  `Snip.Fzf.Options`, `Snip.Fzf.Process` and `Snip.Walk`, never another upstream (ADR-0004). Sources hand out records as `byte[]`; the finder turns them
  into items (`Snip.Fzf.Session`'s `FzfItemStore.AppendChunk`), so `--ansi`, `--with-nth` and UTF-8 decoding are the
  items' concern, not a source's.
- Each area keeps its own subfolder and namespace (`Snip.Fzf.Source.Reading`), so tasks in different areas never touch
  the same files.
- Units inject the stream and a `TimeProvider`; tests use `ScriptedStream` and `ManualTimeProvider` (in
  `Snip.Fzf.Source.UnitTests/Reading`) and never sleep.

## Reading

- `FzfStreamSource` is fzf's `Reader.feed` and event poller (`src/reader.go`). `ReadToEndAsync` reads 64 KiB at a time
  and writes chunks of records to `Chunks` (an unbounded channel): a chunk goes out when it holds `ChunkSize` records
  (fzf's `chunkSize`, 1,024) or when its oldest record has waited `PublishInterval` (fzf's `readerPollIntervalMin`,
  10 ms), even while the stream is silent. Under `--sync` (`HoldsUntilEnd`) every chunk waits for the end.
- `EndOfInput` is fzf's `EvtReadFin`: it completes when the stream has ended and every chunk is on `Chunks`.
  Cancellation drops records not yet in a chunk, cancels `EndOfInput` and completes `Chunks` with the
  `OperationCanceledException`; a stream failure faults both.
- `FzfRecordSplitter` cuts records, and other sources (a command's output) reuse it. Measured with fzf 0.76.0
  (2026-12-18, `fzf -f ''`, Windows `fzf.exe` and Linux `fzf` in WSL):
  - A record ends at each newline, or at NUL under `--read0`; a last record without one is kept; empty lines are records.
  - A CR before the newline is dropped on Windows only (`printf 'a\r\n'` prints `a\n` on Windows, `a\r\n` on Linux),
    never under `--read0`, and never from a last record without a newline (`printf 'a\r'` prints `a\r\n` on Windows).
    `FzfReadSettings.FromOptions` decides it from `OperatingSystem.IsWindows()`.
  - Invalid UTF-8 is kept as bytes here; fzf prints each bad byte as U+FFFD (`printf 'a\xff\n'` prints `a` EF BF BD),
    which is the items' decoding.
  - A 300,000-byte line is one record.
- Decided: fzf checks for that CR only within the read that holds the newline, so a CR LF split across two reads keeps
  its CR on Windows. `FzfRecordSplitter` drops it after joining, so a record never depends on where reads broke.
- The headless `FzfCandidateReader` in `Snip.Fzf.Filter` reads the whole input at once, is internal, and drops a CR
  on every system; it is not reused here.

## Commands

- `FzfCommandSource` runs one shell command at a time through `IFzfProcessRunner`: `Start` (`FZF_DEFAULT_COMMAND` or a
  `start:reload`), `Reload`, `ReloadSync`. The finder awaits `RunAsync` for its whole life and cancels it to quit; it
  passes a shell already resolved by `FzfShell.WithWindowsProgramPathAsync`. The source knows only its own commands: on
  a reload the finder itself cancels a standard input or walker read still going.
- `Updates` carries `FzfCandidateUpdate`s; the finder applies each as a whole. The first of each command has
  `ReplacesItems`: it comes with the first chunk (`reload`), or with the end (`reload-sync`, `Start` under `--sync`, or
  a command that printed nothing). `EndsCommand` is fzf's `EvtReadFin`; a cancelled command never sends it.
- A new command cancels the running one and starts once it and its output reader have gone. Only the newest waiting
  command runs. `FzfSourceCommand.TemporaryFiles` is disposed after the command, and also for one that never runs
  (fzf leaves the files of a waiting command that a newer one replaces).
- Measured with fzf 0.76.0 (2026-12-21, Linux under tmux, screens captured while the commands ran):
  - `--sync` holds only the first command; a later plain `reload` still shows records as they arrive.
  - The command's standard input and standard error are both the null device (`readlink /proc/self/fd/2`), so its error
    text is never seen.
  - A failing command keeps what it printed; with no items fzf shows `[Command failed: <command>]` (`FailedCommand`).
  - For the finder: typing a query while a plain `reload` has printed nothing yet empties the list at once (`0/2`);
    during a `reload-sync` the query filters the old items (`1/2`).

## Walking

- `FzfWalkerSource` is fzf's `Reader.readFiles` and the parts of its fastwalk 1.0.14 (MIT) that `Snip.Walk` does not
  do. The finder awaits `RunAsync` once and reads `Updates`, the same `FzfCandidateUpdate`s as a command's: the first
  has `ReplacesItems`, the last `EndsCommand`, and cancelling ends it normally without a last update. `FailedCommand` is
  never set: fzf reports no failed walk. `RunAsync` ends with the walk, where `FzfCommandSource`'s runs until cancelled.
- `FzfWalkerSystem` holds every seam (disk, junctions, link targets, working directory, Windows rules); tests use
  `ScriptedTree`.
- Measured with fzf 0.76.0 (2026-12-21, `fzf -f ''` with a terminal as standard input, Linux and Windows):
  - A leading `./` is dropped; a listed directory, the root too unless it is `.`, ends with a separator.
  - Order across directories differs from run to run. Within one: files, then links, then directories, each by name.
  - Without `hidden` only directories whose name starts with `.` go, never files; Windows' hidden attribute is ignored.
    The root follows the hidden and `--walker-skip` rules too, so `--walker-root=node_modules` lists nothing.
  - A link to a directory is left out without `follow`; a broken link is listed as a file with and without it.
  - With `follow`, a link to the root or above it is left out; one to another directory it is inside of is listed, not entered.
  - An unreadable directory is listed, silently. After a root that does not exist (or an empty one,
    `--walker-root=`), no further root is walked.
  - Windows: `--walker-root=src\` lists `src\\` first; only backslashes make a `--walker-skip` value a path; `MSYSTEM`
    turns separators to `/`; a junction is listed as a file and never entered, unless it is the root.
- Decided: a followed link to a Windows drive's root is left out when the walk's root is below it, as on Linux. fzf's
  source compares `C:\\` there, never matches, and so would walk the whole drive (read, not measured).
- `Snip.Walk` calls a junction a link. `FzfWalkerFileSystem` turns it into a file by its reparse tag (`WindowsJunction`).
