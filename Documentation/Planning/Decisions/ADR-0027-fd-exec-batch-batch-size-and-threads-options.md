# ADR-0027 — fd's --exec-batch, --batch-size and --threads parse as fd 10.5.2's clap rules do

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-050)

## Context

`snip find` must carry fd's `-X`/`--exec-batch`, `--batch-size` and `-j`/`--threads` in
`FdOptions` so the exec wiring (BL-048) can run them. Measured with the pinned fd 10.5.2:

- `--threads` is a `NonZeroUsize`: `0` gives `number would be zero for non-zero type`, other bad
  values Rust's `usize` messages; `--batch-size` is a `usize`.
- `-x` with `-X` is refused once every argument is read, naming the one given first:
  `error: the argument '<first>' cannot be used with '<other>'`, usage line the used arguments
  without the other.
- `--batch-size` with neither `-x` nor `-X` is refused as a missing required
  `--exec-batch <cmd>...`, usage line that token then the used arguments; with `-x` fd accepts it.

## Decision

- `FdOptions` gains `ExecBatchCommands`, `BatchSize` (fd's default 0, no limit) and `Threads`,
  `null` when not given: the default fd takes (the number of logical CPUs) is the consumer's
  to compute, so the parser reads no ambient machine state.
- The two checks run after the parse in `FdCommandLineReader`, in clap's order: conflict first.
- Until BL-048 runs `--exec-batch`, `snip find` refuses it as not yet ported, as it does `--exec`,
  rather than search and ignore the command.

## Consequences

The three names leave the not-yet-ported set. Errors match fd 10.5.2 byte for byte
(`ExecOptionParsingTests`).
