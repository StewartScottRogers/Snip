# ADR-0162 — Miller's DSL redirects write through file, pipe and record-writer seams

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-312)

## Context

mlr 6.24.0's `print`, `printn`, `dump`, `tee`, `emit`, `emitp` and `emitf` take a redirect: `> "file"`,
`>> "file"`, `| "command"`, `> stdout` or `> stderr` (`pkg/dsl/cst/print.go`, `dump.go`, `tee.go`,
`emit_emitp.go`, `emitf.go`, `pkg/output/file_output_handlers.go`). Records redirected by `tee` and `emit`
are written by a record writer for the main options with any main flags `put` or `filter` took
(`put --ojson`, Go's `FLAG_TABLE.Parse` over a copy of the main options). `Snip.Miller.Dsl.Evaluator`
must not touch the disk or start a process in a unit test, and it does not know the main options, the
main flag table (`Snip.Miller.Options`) or the record writers (`Snip.Miller.Formats`): `MillerCommand`
(BL-176) composes those.

## Decision

- **Three seams in `DslVerbEnvironment.Redirects`.** `IDslOutputFiles` opens a file to write or
  append; `IDslOutputPipes` starts a command and gives its standard input; `IDslRecordWriters` parses one
  main flag for the verb (`ParseWriterFlag`, `-1` when it is not a main flag, so the verb says
  `option not recognized`) and makes an `IDslRecordWriter` for the main options with the verb's flags
  over them, telling `emit` whether and with what separator to flatten (Go's `DecideFinalFlatten`). The
  real implementations belong to the command.
- **The evaluator keeps Go's handler logic.** Each redirected statement has its own handlers, one per
  target name, opened at the first write (so `>` truncates then) and closed at end of stream in the
  order the statements were compiled; a record writer is made at a handler's first record (so an
  unknown format leaves an empty file and stops with mlr's message), and its end of stream is written
  when the handler closes. The target is evaluated at each write: anything but a string stops with
  `output redirection yielded <type>, not string`.
- **Standard streams as mlr has them.** `print > stdout` and `dump > stdout` go down the record stream
  and `> stderr` out at once, exactly as unredirected. `tee` and `emit` to `stdout` or `stderr` buffer
  until end of stream, as mlr's buffered handlers do, then write through
  `IDslTextOutput.WriteStandardOutputAheadOfRecords` (ahead of the records the host still holds, which is
  where mlr's text lands) or `WriteStandardError`.
- **Quirks kept.** `tee` and `emitf` never flatten; `emit` and `emitp` flatten for non-JSON formats.
  A redirected `emit` splits its emittables from its names by Go's redirected rule, not the
  unredirected one. `tee` in a function an `end` block calls makes the function return error.

## Consequences

- Unit tests drive redirects through fakes (files in a dictionary written at close as mlr's buffered
  handlers leave them, commands that keep their input, record writers from `Snip.Miller.Formats`) and
  pin mlr's bytes.
- How much of the record stream the host holds when redirected standard output is written is the
  host's choice; mlr's own order for large outputs depends on its 4096-byte buffers.
