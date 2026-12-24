---
id: BL-701
title: Read gzip, zlib and bzip2 input in snip data, by flag and by file name
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-672]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerInputOpener.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerInputDecompression.cs, Original/Miller/Snip.Miller.UnitLibrary/IMillerFiles.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDiskFiles.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOptionsCopy.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerJoinLeftRecords.cs, Original/Miller/Snip.Miller.UnitLibrary/Snip.Miller.UnitLibrary.csproj, Original/Miller/Snip.Miller.UnitTests/FakeMillerFiles.cs, Original/Miller/Snip.Miller.UnitTests/MillerDiskFilesTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerInputOpenerTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerJoinLeftRecordsTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerCompressedInputDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.Decompression.UnitLibrary, Original/Miller/Snip.Miller.Decompression.UnitTests, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvFieldReader.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json, Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml/Input/YamlRecordReader.cs, Original/Miller/Snip.Miller.Yaml.UnitLibrary/Scanning/YamlTextBuilder.cs, Original/Miller/Snip.Miller.Yaml.UnitTests/Scanning, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Snip.slnx, THIRD-PARTY-NOTICES.txt, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0307-snip-data-decodes-gzip-and-zlib-input-with-its-own-port-of-gos-inflate.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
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

- [x] `MillerCompressedInputDifferentialTests` compares every measured case above except the endless one with mlr byte for byte, for main input, standard input and join's left file.
- [x] A unit test pins that a CSV file cut short inside its gzip data ends, and `KnownDifferences.txt` says so.
- [x] A unit test reads the first record of a stream that would decompress to more than 1 GiB and shows that no more than 1 MiB was decompressed.
- [x] `--zstdin`, and a file name ending in `.zst`, answer not yet ported, exit 2.
- [x] `--gzin`, `--zin` and `--bz2in` are gone from `MillerUnportedOptions`, and `snip --ai-help` names them as working.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

- `touches` was widened; no other task in `Doing` named the added paths, apart from shared list files. .NET 10's `DeflateStream` cannot
  say where the data ends and loses text before damage, so gzip and zlib have their own decoder and project (ADR-0307). The readers changed
  because each makes something else of an input that fails while it is read, and because text too long for a .NET string must end in an error.
- Measured with mlr 6.24.0, for DKVP, NIDX, CSV, TSV, PPRINT, Markdown, XTAB, JSON, JSON Lines and YAML, over whole, cut, damaged, wrong
  checksum, trailing rubbish and two-stream data in gzip, zlib and bzip2. At an error the line formats end silently and drop a last line
  without its line feed, exit 0; XTAB also writes Go's message, exit 0; JSON and YAML report it, exit 1; CSV never ends.
- "Rubbish after a stream is ignored" holds for zlib. For gzip and bzip2 it is an error to mlr too, which the line formats do not show.
- An input that does not open leaves `FILENAME`, `NR` and `FILENUM` as they were. `file://` is taken off once, and nothing is decoded.
- snip and mlr differed where `KnownDifferences.txt` says (five lines), on a directory (BL-771), on bytes that are not UTF-8 (BL-640), and
  on one damaged Markdown file, which mlr also reads past its first bad row when it is not compressed.
- The differential tests hold DKVP, NIDX, XTAB, JSON and YAML. The other formats were compared by hand with the build before the last changes
  to the length limits.
- A text over the limit was tried with 1.1 GB of `x` in 5 MB of gzip: DKVP and JSON ended with exit 1. YAML had not finished after 150 s, and
  its limit is tested only with a lowered one.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ee06ec3f ec113904 42875bf2 9f1f5db2 afd8c3e5 d006a1c9.
- 2026-12-23: Doing -> Done. Compressed and file:// input match mlr 6.24.0 in 94 differential tests; every quality gate passes for the four libraries changed; follow-ups BL-770 and BL-771.
