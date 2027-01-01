# Snip.Jq.UnitLibrary

`snip json`: the jq port's command (https://github.com/jqlang/jq). Wiring only: it composes the Jq part libraries beside it and returns jq's own exit codes. Packed as `Snippy.Jq`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

jq-1.8.2's own code is under the MIT licence, confirmed on 2026-12-17 from `COPYING` at tag jq-1.8.2 ("jq is copyright (C) 2012 Stephen Dolan" and the MIT permission text) (ADR-0003). GitHub's detection asserts nothing (`NOASSERTION`) because `COPYING` also carries the notices of code jq bundles: David M. Gay's `dtoa.c` and `g_fmt.c`, decNumber (ICU licence), Heimdal (BSD-2-Clause) and NetBSD `strptime()` (BSD-2-Clause). jq's manual (`docs/`) is CC BY 3.0. Evidence in `Documentation/Product/Upstreams/Jq.md`.

**The port may read jq's own source** (the C files and `src/builtin.jq`) and translate it to C#. It does not translate the bundled third-party code: number formatting, decimal literals and `strptime` are built from the base class library and the measured behaviour. A part task that must read one of those bundled files adds its notice to the attribution below first.

Whatever ships code derived from jq carries this notice and the MIT permission text:

> snip json is a C# port of jq 1.8.2.
> jq is copyright (C) 2012 Stephen Dolan. Licensed under the MIT License.

## Oracle and layout

The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002); `Documentation/Product/Upstreams/Jq.md` holds the measured options, exit codes and environment. The Windows build writes CR LF unless `-b` is given; Linux and macOS write LF. The part libraries and what each may reference are ADR-0081: `Snip.Jq.Json` (values, reading, writing), `Lexer`, `Parser`, `Evaluator`, the four `Builtins.*` libraries and `Options`; this project only wires them.

## The wiring (BL-221)

- `JqCommand` reads the command line (`Snip.Jq.Options`) and answers help, version, build configuration and usage errors; `--debug-dump-disasm` and `--debug-trace` answer not yet ported (exit 2). `--run-tests` goes to `JqTestSuite` and `JqTestFile` (`src/jq_test.c`, ADR-0600). A run goes to `JqRun` on a thread with a 256 MiB stack (`JqDeepStackRunner`): jq recursion runs on the heap (ADR-0412), but comparing values and reading the program's nodes recurse on the thread's stack as deep as the value or the text nests, and an overflow would kill the process. A program that recurses past the evaluator's limit ends with jq's `cannot allocate memory` and its abort's exit code.
- `JqRun` is `main` and `process` from `src/main.c`: `JQ_COLORS` (and `Failed to set $JQ_COLORS`), the program or `-f` file (`jv_load_file`), module settings (`-L` paths through `jq_realpath`, or the default list; `$ORIGIN` is the running application's directory; `HOME`, then on Windows `USERPROFILE`, `HOMEDRIVE`+`HOMEPATH`), every builtin library registered, `$ARGS`, `$JQ_BUILD_CONFIGURATION`, the input loop and jq's exit code (`-e`'s `last_result`).
- Headless: standard output is never treated as a terminal, so there is no colour without `-C` and no program means `.` (jq's own rule when either stream is not a terminal).
- `JqInputs` is `jq_util_input_*` (`src/util.c`): files in order, `-` for standard input, read as values are asked for, never whole, in jq's pieces of a line or 4091 bytes, so `input_filename`, `input_line_number` and error positions (`<stdin>:N`, `<unknown>` before any input) match; a file that cannot be opened is reported and stops the loop before the next input (exit 2). Standard input is read in text mode on Windows unless `-b`; input files always.
- `JqStreams` writes everything with LF and turns it into CR LF in text mode (Windows without `-b`), standard error included.
- `JqSystem` holds the seams; `JqDiskFiles` is the real disk (text mode on Windows; a directory is `Permission denied` on Windows, `It's a directory` for `jv_load_file` and `Is a directory` for an input file elsewhere; Linux and macOS answers are from the source, not measured). Tests use `FakeJqFiles` and `JqRunner`.
- `halt_error(n)` keeps its sign in `JqHalt.Code`; `JqRun.ExitCode` gives `abs(n)` under `-e` and 0 for a negative n without it. `-4` is also jq's "no output" code, so after an earlier input gave output `-e` exits by that output instead (measured).
- Known difference: `realpath` on Linux and macOS is `Path.GetFullPath` of an existing path, without resolving symbolic links.
- A cancelled run throws `OperationCanceledException` (ADR-0381, ADR-0439): `JqCommand` makes one `CancellableCalls` for it, and `JqSystem.ForOneRun` reads files through that.
