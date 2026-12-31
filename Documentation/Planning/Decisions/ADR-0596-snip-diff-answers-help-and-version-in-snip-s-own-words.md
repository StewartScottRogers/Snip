# ADR-0596: snip diff answers --help and --version in Snip's own words

- Status: Accepted
- Date: 2026-12-31
- Decided by Claude under Stewart's delegation

## Context

`snip diff`'s refusals are GNU diff's words and end `Try 'diff --help' for more information.`, so `--help` has to answer.
ADR-0002 asks for the upstream's bytes, but GNU diff's help and version text are part of a GPL-3.0 program (ADR-0590), and its
version text names another program and its authors.

## Decision

`--help` writes Snip's own help, naming every option taken. `-v` and `--version` write `snip diff, following GNU diff 3.12`.
Both go to standard output with exit code 0. None of GNU's text is copied.

What is followed is the behaviour, measured from the pinned binary: each of the three ends the reading of the command line where
it stands. What follows is not looked at, not even an unknown option or missing operands; a refusal met before it still ends
with exit code 2.

## Consequences

- Standard output differs from GNU diff's for these options; differential tests compare the exit code and standard error.
- GNU diff reads an `-X` file as it meets the option, `snip diff` after the command line, so with a file that is not there
  before `--help`, diff ends with 2 and `snip diff` writes the help. Noted in `KnownDifferences.txt`.
- A new option of `snip diff` is added to `DiffHelpText` too.
