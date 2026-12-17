# ADR-0009 — Match globs on UTF-8 bytes with a hand-built automaton

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

`Snip.Globset` supplies the globs of `snip find`, `snip search` and `Snip.Ignore`. Its reference is
ripgrep's globset crate at the pinned 16.0.0. ripgrep's licence intake (BL-019) had not run, so ADR-0003
closed its source. The pinned binary was not available either: the machine had ripgrep 15.1.0.

## Decision

- The library is an independent implementation, from globset's documented syntax and the observed
  behaviour of `rg`. No ripgrep source was read.
- **The behaviour the documentation leaves open was measured on ripgrep 15.1.0, not the pinned release,**
  with `rg --files` and `-g`, `--iglob` and `--ignore-file`. It is provisional until the
  follow-up task "Re-measure Snip.Globset on the pinned ripgrep 16.0.0" repeats the measurements.
- Globs match UTF-8 bytes, not characters. In 15.1.0 `?.txt` does not match `é.txt` but `??.txt` does, and
  only ASCII letters fold case.
- Each glob compiles to a nondeterministic automaton that Snip simulates itself. `Regex` works on UTF-16
  and so cannot match single UTF-8 bytes, and its default engine backtracks on hostile globs.
- Paths are separated by `/` on every platform; the caller converts. The library reads no ambient state.
- A syntax error carries its kind, pattern and range. Its message is Snip's own wording: upstream's text
  is each port's to measure from its pinned binary.

## Consequences

Good: matching time is bounded by glob length times path length, and answers are the same on every
platform. Bad: a difference between 15.1.0 and 16.0.0 stays unseen until that task is done, and `GlobSet`
tries its globs one by one, which a later task may speed up without changing its API.
