---
id: BL-515
title: Open standard output with a stream that reports when its reader has gone, in Snip.StandardStreams
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Shared/StandardStreams]
requirement: none
created: 2026-12-22
completed:
---
# BL-515 — Open standard output with a stream that reports when its reader has gone, in Snip.StandardStreams

## Goal

`ProcessStandardStreams` can open standard output as a stream whose write throws once the program reading the pipe has gone, on Windows, Linux and macOS, so `Snip.Console` (BL-492) can tell commands.

## Context

BL-492 needs this, and this library's CLAUDE.md asks for a change here to be its own task. Today both sides drop the error: on Windows `OpenOutput` is `Console.OpenStandardOutput`, whose stream ignores it, and off Windows `UnixStandardDescriptor.Write` answers a broken pipe (errno 32) as if everything was written.

Suggested shape, additive so that no command changes before BL-492 uses it:

- A public `OutputReaderGoneException : IOException`, so a host can tell a gone reader from any other input or output failure, while `RipgrepRun`, which catches `IOException`, needs no new reference.
- A new `ProcessStandardStreams` method beside `OpenOutput` that opens the reporting stream. `OpenOutput` (used by `FzfStandardStreams` too) and `OpenError` go on dropping the error.
- `DescriptorStream` decides whether the exception is dropped or passed on, so its tests cover both with a fake descriptor.
- On Windows, an `IStandardDescriptor` over the standard output handle with kernel32 `WriteFile`, which reports a gone reader as ERROR_BROKEN_PIPE (109) or ERROR_NO_DATA (232). Not a `FileStream`: it keeps a file position of its own (this library's CLAUDE.md, ADR-0180), so output of a child process to the same file would be overwritten. Handle a write that takes only part of the bytes.

## Acceptance criteria

- [ ] `DescriptorStreamTests` show that a write to a descriptor whose reader has gone throws `OutputReaderGoneException` from the reporting stream, and is dropped by the stream `OpenOutput` and `OpenError` use.
- [ ] On Windows, a write through the real descriptor to a pipe whose read end is closed throws `OutputReaderGoneException`, shown by a test marked `[OSCondition(OperatingSystems.Windows)]`.
- [ ] Output redirected to a file, and appended to one, is byte for byte what it was, including when a child process writes to the same file in between.
- [ ] `OpenOutput` and `OpenError` behave as before; no command's exit code or output changes in this task.
- [ ] An ADR and the library's CLAUDE.md say which stream reports a gone reader and which drop it.
- [ ] Snip.StandardStreams meets the quality gates (Measure-CodeQuality.ps1).
## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Claimed for a subagent Criteria at claim: fef9464f 59215015 0d64fc78 e0fb1658 a79ccc03 c2029fb6.
