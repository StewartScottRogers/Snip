# ADR-0016 — fd's option parser: the ported slice, clap's errors, and options not yet ported

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

BL-006 ports fd 10.5.2's command line into `Snip.Fd.Options.UnitLibrary` for the options of the first
slice (`Documentation/Product/Upstreams/Fd.md`). fd knows about 70 long names. Its parser, clap, also
suggests a similar long name for an unknown one and prints a usage line that names the arguments
already used. Snip has to decide three things: what it does with an fd option outside the slice, how it
copies clap's errors, and which program name the usage line shows.

## Decision

1. **The slice parses. Any other fd option is refused as not yet ported.** An option fd knows but Snip
   has not ported (`--size`, `-q`) gives `snip find: option '<name>' is not yet ported from fd.` on
   stderr and exit 2, the same as `NotYetPorted`. Snip never accepts an option and then ignores it.
2. **clap's errors are copied as measured from the fd 10.5.2 binary**, not from clap's source:
   - unknown arguments, with the `a similar argument exists` tip or the `to pass ... use '-- ...'` tip;
   - the usage line, which lists the options already used (a repeated switch or single-value option
     moves to the end, an appended one keeps its place), then `<pattern>`/`[pattern]` and
     `<path>...`/`[path]...`;
   - `a value is required`, `invalid value` (with Rust's `usize` messages for `--max-depth`) and
     `unexpected value ... no more were expected`.

   The suggestion is the long name or alias with the highest Jaro similarity above 0.7, the measure
   clap uses (strsim). A tie goes to the later name in clap's key order. Snip holds fd's whole list of
   long names, hidden ones included, so the tip names the same option fd names. `--owner`/`-o` exist
   only in Unix builds of fd, so on Windows they are unknown arguments, as they are to fd there.
3. **The caller passes the program name** (`fd` on Linux and macOS, `fd.exe` on Windows). The parser
   does not choose it, so the composing command decides it when it wires the parser.

## Consequences

- The slice is complete and matches fd byte for byte on the measured error cases. Each later option
  task moves its option from fd's name list into the slice and adds what it sets.
- A user who passes an unported option is told so rather than getting silently wrong results.
