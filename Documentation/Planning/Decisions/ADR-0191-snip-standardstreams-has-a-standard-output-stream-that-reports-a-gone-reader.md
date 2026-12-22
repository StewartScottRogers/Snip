# ADR-0191 — Snip.StandardStreams has a standard output stream that reports a gone reader

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-515)

## Context

`rg x big.txt | head -1` exits 1, because its write fails once `head` has gone. `snip` cannot know: on Windows .NET's console
stream drops that error, and off Windows Snip's own stream did the same on purpose (ADR-0185).

## Decision

- **A second way to open standard output, not a change to the first.** `ProcessStandardStreams.OpenOutputReportingGoneReader`
  gives a stream whose every write throws once the reader of the pipe has gone. `OpenOutput` and `OpenError` go on dropping what
  is written then. No command uses the new stream yet: BL-492 opens it in `Snip.Console`.
- **`OutputReaderGoneException`, an `IOException`.** The host can tell a gone reader from a full disk, while a command that
  catches `IOException`, as `snip search` does, needs no reference to this library.
- **The descriptor always reports; `DescriptorStream` drops or passes on.** Tests cover both with a fake descriptor.
- **On Windows, kernel32's `WriteFile`** on the standard output handle, which gives ERROR_BROKEN_PIPE (109) or ERROR_NO_DATA
  (232) for a gone reader. Not a `FileStream`, for ADR-0180's reason. The console itself keeps .NET's stream: it has no reader to
  go. A process with no usable standard output gets `Stream.Null`, as from `Console`.

## Consequences

Measured with a small program on Windows and in a Linux container, the old stream against the new: 10,000,300 bytes to a file and
to a pipe, an append to a file, and a child process writing to the same file in between, are the same byte for byte. With
`head -c 1` reading, or a reader gone before the first write, the new stream throws and the old one does not. macOS was not run;
CI runs the unit test over a real pipe there.

A `StreamWriter` over the new stream throws again when it is flushed or disposed after the reader has gone, so whoever catches the
exception must not flush it again.
