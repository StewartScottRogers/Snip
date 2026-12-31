# Snip.Diff.UnitLibrary

`snip diff`: compare two files, in GNU diff's normal or unified format. It only reads.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence

GNU diffutils is GPL-3.0-or-later: **never open or read its source**, or anything that quotes it (ADR-0590). This is an
independent implementation from the manual, published algorithms and the pinned binary's behaviour.

## Oracle

GNU diff 3.12, in `UpstreamVersions.json` under `oracles`; `Get-UpstreamBinaries.ps1 -Upstream diffutils` fetches it.
Differential tests: `Conformance/Diff`. macOS has none, and CI installs none, so they end Inconclusive there.

## What is here

- `DiffCommand`: wires the run. Exit 0 the same, 1 different, 2 trouble.
- `DiffOptionParser`: `getopt_long` over all of GNU diff's options; only `--normal`, `-u`, `-U`, `--unified` are ported.
- `DiffOperands` and `DiffContent`: standard input, a directory beside a file, binary detection, the size limits.
- `NormalFormat`, `UnifiedFormat`, `DiffNames` (quoting), `DiffTimestamps`, `DiffByteOutput` (files' bytes unchanged).
- `IDiffFileSystem`: the disk, read only. Tests use `DiffRun`.
- `DiffAiHelp`: the `snip --ai-help diff` section. Keep it in step with every option and exit code.
- Which lines are shown as changed is `Snip.Diff.Comparison`'s (ADR-0591).
