# ADR-0035 — ripgrep's searcher reads in 64 KiB buffers and transcodes with .NET's encodings

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-061)

## Context

`Snip.Ripgrep.Searcher` ports ripgrep 16.0.0's line search: context (`-A`, `-B`, `-C`, `--passthru`),
`-m`, `--stop-on-nonmatch`, binary detection, `-E` and `--max-bytes`. Measuring the pinned binary showed
that where a NUL byte is reported, and whether matches before it print, depends on how ripgrep reads:

- A file the walk finds (`quit` mode) is dropped, unsearched, when the NUL lies in the same 64 KiB read
  as an earlier match (`hello\nabc\0x\n` prints nothing); a match in an earlier read prints, then
  `WARNING: stopped searching binary file after match (found "\0" byte around offset 70012)`.
- With `--binary` (`convert` mode) the NUL's offset is reported as soon as the read holding it is
  loaded, NULs become line terminators and the search goes on (`-c` counts every match).
- A file named on the command line is memory-mapped: only the first 64 KiB is looked at, so a NUL past
  it is never reported (`--mmap` and the default agree; `--no-mmap` reports it).
- `-E` takes WHATWG labels; a UTF-8 or UTF-16 byte-order mark overrides any label but `none`; offsets
  are in the transcoded UTF-8; the unknown-label text is `grep config error: unknown encoding: <label>`.
- After `-m` is reached, after-context lines the matcher selects are reported as matches, except under
  `--passthru`; `--stop-on-nonmatch` reports the first unselected line as after-context, then stops.

## Decision

- `LineReader` reads `SearcherOptions.BufferCapacity` bytes at a time (64 KiB, ripgrep's default),
  keeps a partial line across reads, doubles the buffer for a line longer than it, and looks for a NUL in
  each read's new bytes. `BinaryDetection` is `None`, `Quit` or `Convert`;
  `DetectBinaryInFirstBufferOnly` stands for the memory-mapped case. Which mode applies to which file is
  the command's choice (BL-066).
- `LineSearcher.Search` returns a lazy sequence of `SearchEvent`s (match, context, context break,
  binary data) in the order ripgrep's searcher calls its sink; the caller stops reading by stopping the
  enumeration, as ripgrep's printer does by returning false. The message text for binary files stays
  with the printer. The search is synchronous: it reads a `Stream` the caller opened, and no I/O here
  needs to await.
- Encodings come from the base class library: UTF-16 from `UnicodeEncoding`, the legacy encodings from
  `CodePagesEncodingProvider` (part of the shared framework), streamed through
  `Encoding.CreateTranscodingStream`. UTF-8 is never transcoded, as ripgrep passes it through. The
  WHATWG label table lives in `EncodingLabels`, without the replacement encoding's labels, which ripgrep
  refuses. ISO-8859-10, -14, -16 and x-user-defined have no .NET decoder; BL-081 builds them by hand.
- `--max-bytes` cuts the raw bytes before the byte-order mark is sniffed and before transcoding.

## Consequences

The buffer boundaries match ripgrep's for raw files. For transcoded files the transcoding stream's own
reads decide where a NUL is first seen; a NUL survives transcoding only when the text holds U+0000, so
the difference is not expected to show. Until BL-081 lands, the four encodings .NET lacks answer
`unknown encoding` where ripgrep searches.
