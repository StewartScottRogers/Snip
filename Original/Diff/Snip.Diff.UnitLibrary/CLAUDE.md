# Snip.Diff.UnitLibrary

`snip diff`: compare two files or two directories, in GNU diff's normal or unified format. It only reads.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence

GNU diffutils is GPL-3.0-or-later: **never open or read its source**, or anything that quotes it (ADR-0590). This is an
independent implementation from the manual, published algorithms and the pinned binary's behaviour.

## Oracle

GNU diff 3.12, in `UpstreamVersions.json` under `oracles`; `Get-UpstreamBinaries.ps1 -Upstream diffutils` fetches it.
Differential tests: `Conformance/Diff`. CI installs it on Windows and Linux; macOS has none, so they end Inconclusive there.

## What is here

- `DiffCommand`: wires the run. Exit 0 the same, 1 different, 2 trouble.
- `DiffOptionParser`: `getopt_long` over all of GNU diff's options; what is ported is in `Switches` and its two neighbours.
- `DiffOperands`: two files, two directories, or a file beside a directory; what `-N` and `-P` take as empty.
- `DirectoryComparison`: the walk, on its own stack, with the loop check (ADR-0592). `ExcludedNames`: `-x`'s fnmatch.
- `FileComparison` and `DiffContent`: standard input, binary detection, the size limits, `--strip-trailing-cr`.
- `DiffSession`: the exit code, the complaints and the words a directory comparison shares with a file one.
- `NormalFormat`, `UnifiedFormat`, `DiffNames` (quoting), `DiffTimestamps`, `DiffByteOutput` (files' bytes unchanged).
- `IDiffFileSystem`: the disk, read only. A special file in a directory is named, never opened. Tests use `DiffRun`.
- `DiffAiHelp`: the `snip --ai-help diff` section. Keep it in step with every option and exit code.
- Which lines are shown as changed, and what `-i`, `-w`, `-b`, `-Z` and `-E` ignore, is `Snip.Diff.Comparison`'s.
