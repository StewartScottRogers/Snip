# ADR-0600 — snip json runs jq's test files, and writes its self-test headings without running them

- **Status:** Accepted
- **Date:** 2027-01-01
- **Decided by Claude under Stewart's delegation**

## Context

`jq --run-tests [--skip n] [--take n] [file]...` is `jq_testsuite` in jq-1.8.2's `src/jq_test.c`. Measured on the pinned
Windows binary: each test file, or standard input, is read with `fgets` into 4096 bytes; a test is a program, its input and
its outputs, or `%%FAIL` and a compile error; the first file with a failure ends the run with exit code 1, a `--skip` past the
end with 2. Programs get no `--arg` variables, no inputs, no search path but `-L`'s, no `debug` or `stderr` output. When every
file passes, jq then runs unit tests of its C library and C API, which print `Test jq_state: ...` and similar headings.

## Decision

- `JqTestSuite` and `JqTestFile` translate the test-file runner. Programs are compiled and run by the same compiler, evaluator
  and builtins as any other `snip json` program, on the same thread and with the same limits, so a test file can do nothing a
  program cannot. Nothing is written but standard output and standard error; no program is started.
- After a passing run Snip writes the same headings as jq, so the bytes match, and runs nothing under them: they test a C API
  that Snip does not have. `--ai-help` says so.
- `--debug-dump-disasm` and `--debug-trace` with `--run-tests` stay not yet ported.
- A directory named as a test file is `fopen: Permission denied` on Windows (measured). Elsewhere `fopen` opens it and the
  first read fails, so there are no tests in it (from the C library's behaviour, not measured).
- Bytes that are not UTF-8 are decoded with replacement characters before they are printed back, where jq prints them raw.
