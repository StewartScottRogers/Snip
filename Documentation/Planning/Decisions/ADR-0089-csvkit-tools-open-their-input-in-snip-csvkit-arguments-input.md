# ADR-0089 — csvkit tools open their input in Snip.Csvkit.Arguments' Input layer

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-144)

## Context

csvclean was the first csvkit tool to be ported (BL-144). Like every tool that does not override
`f`, it reads `self.input_file`, which `CSVKitUtility.run` opens through `_open_input_file` and
`LazyFile` (csvkit 2.2.0 `csvkit/cli.py` lines 32-70 and 268-294). It reads standard input
reconfigured to `-e`, or the file, opened lazily in text mode with `gzip`, `bz2`, `lzma` or
`zstandard` picked by its extension, with every NUL removed from each line. No task covered this
shared layer, and no csvkit installation exists to measure (ADR-0066).

## Decision

- The layer lives in `Snip.Csvkit.Arguments` under `Input/`, beside `Common/`, so every csvkit tool
  library uses it: `CsvkitInputFile` (the input file), `PythonCodecs` (codec lookup and strict
  decoding), `PythonStrings` (`repr`, `str.split` whitespace) and `CsvkitToolEnvironment` (the
  environment, terminal state and the file-opening seam a tool's entry point takes).
- A file is opened only when its lines are first read, as `LazyFile` does, so argument errors come
  before a missing file. It is read whole, decoded strictly, read in universal newlines mode
  (`\r\n` and `\r` read as `\n`, CPython's `newline=None`), and NULs are removed from each line.
- Standard input is the text the host gives (`SnipInvocation.Input`), so `-e` applies to files
  only. Its lines end only at `\n`, as CPython reads `sys.stdin` on POSIX (`newline="\n"`); the
  oracle's Windows behaviour (universal newlines) is not followed.
- Codec names are normalised as Python does (lower case, `_` and spaces as `-`). `utf-8-sig`,
  `utf-16` and `utf-32` handle their byte-order marks as Python's codecs do; the common UTF and
  Latin-1 aliases are mapped by hand; any other name goes to .NET's `Encoding.GetEncoding`
  (with the code pages provider, `cpNNNN` as code page NNNN). An unknown name raises
  `LookupError: unknown encoding: <name>`. Bytes the codec rejects raise .NET's
  `DecoderFallbackException`, which the handler reports as Python's `UnicodeDecodeError` hint.
  Because the whole file is decoded at once, a decoding error in a large file is reported before
  any output, where Python reports it after the rows it decoded first.
- `.gz` is decompressed with `GZipStream`. A file not starting with the gzip magic raises
  `gzip.BadGzipFile: Not a gzipped file (b'..')`; any other corrupt body raises `zlib.error`.
  `.zst` is read as plain text, since `zstandard` is an optional extra a plain install lacks.
  `.bz2` and `.xz` raise `NotImplementedError` until hand-built decoders land (BL-236).
- Opening errors carry Python's names and errno text: `FileNotFoundError` (`[Errno 2]`),
  `PermissionError` (`[Errno 13]`) and `IsADirectoryError` (`[Errno 21]`, POSIX's answer).

## Consequences

Each tool library takes the arguments after its name, standard input, output and error and a
`CsvkitToolEnvironment`, with an overload that uses `CsvkitToolEnvironment.FromProcess()`, so
`snip csv` registers it with one line (BL-156). The reader keyword arguments are extracted inside
the exception handler, so an `OverflowError` from `-z` prints the handler's line where csvkit,
whose handler is not yet installed at that point, prints a full traceback.
