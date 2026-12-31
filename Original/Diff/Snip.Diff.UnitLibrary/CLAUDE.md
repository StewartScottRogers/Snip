# Snip.Diff.UnitLibrary

`snip diff`: compare files or directories and write what differs in GNU diff's formats. It writes no file; `-l` starts `pr`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence

GNU diffutils is GPL-3.0-or-later: **never open or read its source**, or anything that quotes it (ADR-0590). This is an
independent implementation from the manual, published algorithms and the pinned binary's behaviour.

## Oracle

GNU diff 3.12, in `UpstreamVersions.json` under `oracles`; `Get-UpstreamBinaries.ps1 -Upstream diffutils` fetches it.
Differential tests: `Conformance/Diff`. CI installs it on Windows and Linux; macOS has none, so they end Inconclusive there.

## What is here

- `DiffCommand`: wires the run. Exit 0 the same, 1 different, 2 trouble.
- `DiffOptionParser`: `getopt_long` over all of GNU diff's options; `DiffOptionsBuilder`: what each ported one means (ADR-0593, ADR-0594).
- `DiffHelpText`: `--help` and `--version`, in Snip's words, never GNU's (ADR-0596). A new option goes in it.
- `DiffOperands`: two files, two directories, or a file beside a directory; what `-N` and `-P` take as empty.
- `DirectoryComparison`: the walk, on its own stack, with the loop check (ADR-0592). `ExcludedNames`: `-x`'s fnmatch.
- `FileComparison` and `DiffContent`: standard input, binary detection, the size limits, `--strip-trailing-cr`.
- `DiffSession`: the exit code, the complaints and the words a directory comparison shares with a file one.
- `NormalFormat`, `ContextFormat`, `UnifiedFormat`, `ScriptFormats` (`-e`, `-f`, `-n`); `Hunks`, `HunkHeadings` (`-p`, `-F`).
- `SideBySideFormat` (`-y`) and `ColumnLine`, which cuts a line to its column; every rule in them was measured (ADR-0594).
- `GroupFormats` (`-D` and the group and line formats), `FormatParser`, `FormatPart`, `PrintfSpec`; `DiffPalette` and
  `DiffColouring` (`--color`, `--palette`). Formats and palettes are hostile input: keep their bounds (ADR-0595).
- `LineWriter` (`-t`, `-T`, the columns a character takes), `DiffNames` (quoting), `DiffTimestamps`, `DiffByteOutput` (files' bytes unchanged).
- `DirectoryNames`: how two directories' names pair, also ignoring case.
- `DiffPage` and `PrPager` (`-l`): ask `SideEffectGate` before `/usr/bin/pr`; never start a program on Windows (ADR-0597).
- `LinkComparison` and `UnfollowedDiffFileSystem` (`--no-dereference`).
- `IDiffFileSystem`: the disk, read only. A special file in a directory is named, never opened. Tests use `DiffRun`.
- `DiffAiHelp`: the `snip --ai-help diff` section. Keep it in step with every option and exit code.
- Which lines are shown as changed, what `-i`, `-w`, `-b`, `-Z` and `-E` ignore, `-B`, `-I` and the regular expressions are `Snip.Diff.Comparison`'s.
