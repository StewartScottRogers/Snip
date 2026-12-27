# ADR-0131: jq's core builtins reach the host through a process host, and halt by exception

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-240)

## Context

BL-240 ports jq-1.8.2's core C builtins (src/builtin.c's `function_list`, less the string, math,
path, date and module families other tasks own) into `Snip.Jq.Evaluator`'s `Core/`. Some of them
reach outside the program: `env`, `input_filename`, `input_line_number`, `debug`, `stderr`, `halt`
and `halt_error`. Some are not one-output-per-call C functions at all: builtin.jq's
`debug(msgs)` (`(msgs | debug | empty), .`) and the bytecoded `range/2`. And measuring them showed
three places the engine differed from the binary.

## Decision

1. **A process host.** The host gives the core builtins one `IJqProcessHost`: the environment
   object, the current input's file name and line, and two sinks, `WriteDebug` and `WriteStderr`,
   which receive the value. `JqCoreBuiltins.Register(catalogue, host)` adds every core builtin.
   The host renders the bytes with `JqMessageText` (measured): `debug` writes
   `["DEBUG:",x]` with the host's dump options less pretty printing and a newline; `stderr` a
   string raw and anything else as compact JSON, no newline; on Windows each LF in a raw string
   becomes CR LF, as jq's text-mode stderr does.
2. **Halt by exception.** `halt` and `halt_error` throw `JqHalt` (not a `JqError`, so `try` does not
   catch it, as in jq) carrying the exit code and the value to report. The exit code follows
   main.c's `exit(r > 0 ? r : 0)` after C's truncation to `int`: `halt_error(1.7)` exits 1,
   `-1`, `1e10` and `nan` exit 0, `256` exits 256 on Windows (Linux and macOS keep the low 8 bits).
   `JqMessageText.HaltMessage` gives what jq writes: nothing for `null`, a string raw, anything
   else as compact JSON and a newline.
3. **Intrinsics for the generators.** `range/2` and `debug/1` are engine intrinsics (as `empty`,
   `error`, `input`, `path` and `getpath` already are), because an `IJqBuiltin` yields one output
   per combination of argument values. `debug/1` calls the catalogue's `debug/0` per message and
   then yields the input itself, so `path(debug(1))` keeps the path (`[[]]`, as jq). BL-241 may
   replace it with builtin.jq's own definition, which a prelude definition would hide.
4. **`builtins` is jq's measured list.** jq builds `builtins` as a constant when it binds its
   builtins; Snip gives the 226 `name/arity` strings jq-1.8.2 prints, in its order, so a script
   reading it sees jq's answer whatever the catalogue holds.
5. **Engine fixes found by measurement.** jq orders NaN as `null` against a number, so NaN on the
   left sorts first and is never equal (`nan < nan` is true, `nan == nan` false, `[nan,nan] | unique`
   keeps both): `JqValueOrder` now does too, and the sorts are stable merge sorts so they never
   depend on a consistent comparer. Type errors cut a value as `jv_dump_string_trunc` does, closing
   the quote or bracket it opened (`string ("aaaaaaaaaaaaaaaaaaaaaaaa...")`); `JqValueText.Describe`
   now shares the path errors' cut, and three engine tests pinned before measurement were corrected.

## Consequences

BL-221 (wiring `snip json`) implements `IJqProcessHost`, catches `JqHalt` and writes
`JqMessageText`'s text. BL-216 and BL-217 need not port `tojson`, `fromjson`, `tostring`,
`implode`, `explode`, `tonumber`, `infinite`, `nan`, `isinfinite`, `isnan` or `isnormal`: they are
in `Core/`. Not ported here, as other tasks own them: `format`, `split/1`, `startswith`,
`endswith`, `_strindices`, `trim`/`ltrim`/`rtrim`, `_match_impl` (BL-216); the libm functions and
`have_decnum`/`have_literal_numbers` (BL-217); `setpath`, `delpaths` (BL-218); the date functions
(BL-219); `get_search_list`, `get_prog_origin`, `get_jq_origin`, `modulemeta` (BL-215). jq's depth
limits (`Containment check too deep`, `Comparison too deep`) are not reproduced.

## Amendment, 2026-12-26: `JqHalt` carries the code, not the exit code (BL-345, BL-870)

`JqHalt.Code` is `halt_error`'s argument truncated to an integer with its sign kept (the least 32-bit integer when it is out of
range or not a number), and 0 for `halt`. `JqRun.ExitCode` in `Snip.Jq` makes the exit code of it, as main.c does (measured
on jq-1.8.2):

- **Without `-e`** a negative code exits 0 and any other as itself, as Decision 2 says: `halt_error(-3)` exits 0.
- **With `-e`** the exit code is the absolute value: `halt_error(-3)` exits 3. C's `abs` leaves the least integer as it is, so
  `1e10` and `nan` exit -2147483648 on Windows. -4 is also jq's code for no output, so after `halt_error(-4)` the last
  output of an earlier input decides: 1 for `null` or `false`, 0 for any other, and 4 when there was none.
