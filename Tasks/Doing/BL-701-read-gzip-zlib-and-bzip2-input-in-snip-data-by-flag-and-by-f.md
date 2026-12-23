---
id: BL-701
title: Read gzip, zlib and bzip2 input in snip data, by flag and by file name
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-672]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerInputOpener.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerInputDecompression.cs, Original/Miller/Snip.Miller.UnitLibrary/IMillerFiles.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDiskFiles.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOptionsCopy.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerJoinLeftRecords.cs, Original/Miller/Snip.Miller.UnitLibrary/Snip.Miller.UnitLibrary.csproj, Original/Miller/Snip.Miller.UnitTests/FakeMillerFiles.cs, Original/Miller/Snip.Miller.UnitTests/MillerDiskFilesTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerInputOpenerTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerJoinLeftRecordsTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerCompressedInputDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed:
---
# BL-701 — Read gzip, zlib and bzip2 input in snip data, by flag and by file name

## Goal

`snip data` reads compressed input as mlr 6.24.0 does: with `--gzin`, `--zin` or `--bz2in`, and without a flag for names ending in `.gz`, `.z` or `.bz2`.

## Context

Planned in BL-426. Without a flag snip is silently wrong today: `snip data cat p.gz` prints the compressed bytes as a record and exits 0, where mlr prints `a=1` and `a=2`; `join -f p.gz` and `join --gzin -f x` pair nothing and exit 0.

Measured with mlr 6.24.0 (`p` holds `a=1` and `a=2`):

- `mlr cat p.gz`, `p.z`, `p.bz2` and `p.zst` print both records. The end of the name decides, in lower case only: `up.GZ` is read as text. `--gzin cat < file` works; standard input without a flag is never decompressed.
- `--gzin` is applied to every file and also to join's left file: `mlr --gzin join -f gzx -j a gzx` and `mlr join --gzin -f gzx -j a p` both pair. A flag wins over the name.
- Wrong data: `--gzin cat p` gives `mlr: unexpected EOF`; `--gzin cat p.bz2` gives `mlr: gzip: invalid header`; `--zin cat p` gives `mlr: zlib: invalid header`; all exit 1. `--bz2in cat p` prints nothing and exits 0. An empty `.gz` gives `mlr: EOF`, an empty `.z` gives `mlr: unexpected EOF`, both exit 1; an empty `.bz2` is no records, exit 0.
- After such an error the other files are still read: `--gzin cat p.gz p p.gz` prints four records, then the error, exit 1.
- Two gzip or bzip2 streams in one file are both read; two zlib streams give the first only. Rubbish after a stream is ignored, exit 0, for all three.
- Cut short: DKVP prints the records it has and exits 0. `mlr --icsv --ojson cat t.gz`, cut short, writes empty records for ever (stopped by a 10 s limit). snip must not copy that: end as at the end of the data, with a line in `KnownDifferences.txt`.
- `mlr cat file://p` reads `p`; snip answers that it cannot open it. Read `file://` here too. `http://` and `https://` stay refused: Snip never touches the network.
- Not measured: data damaged in the middle and wrong checksums. Measure them before pinning.

Libraries: gzip and zlib are `System.IO.Compression` (`GZipStream`, `ZLibStream`; read the header first where mlr's error text depends on it). bzip2 is `Bzip2Decoder` in `Shared/Decompression` (ADR-0234), through `DecompressedStream`. It decodes one stream at a time, so this port loops over them. `Shared/Decompression` has no zstd: until BL-708 lands, `--zstdin` and a name ending in `.zst` answer not yet ported, exit 2, rather than print compressed bytes.

Memory: decompress as records are read, never a whole file into a `MemoryStream` or string. A small file may decompress to gigabytes; what is held stays one block plus the record being read, and text too long for a .NET string ends in an error, not a crash. Standard input reaches the command as a `TextReader`: take `BaseStream` of a `StreamReader`, as `Yaml/Input/YamlInputBytes.cs` does. This only reads, so `SideEffectGate` is not asked.

`MillerUnportedOptions` sees only the main options, so `join`'s own `--gzin` needs the opener too: one `MillerInputOpener` for `MillerRecordStream` and `MillerJoinLeftRecords`.

## Acceptance criteria

- [ ] `MillerCompressedInputDifferentialTests` compares every measured case above except the endless one with mlr byte for byte, for main input, standard input and join's left file.
- [ ] A unit test pins that a CSV file cut short inside its gzip data ends, and `KnownDifferences.txt` says so.
- [ ] A unit test reads the first record of a stream that would decompress to more than 1 GiB and shows that no more than 1 MiB was decompressed.
- [ ] `--zstdin`, and a file name ending in `.zst`, answer not yet ported, exit 2.
- [ ] `--gzin`, `--zin` and `--bz2in` are gone from `MillerUnportedOptions`, and `snip --ai-help` names them as working.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ee06ec3f ec113904 42875bf2 9f1f5db2 afd8c3e5 d006a1c9.
