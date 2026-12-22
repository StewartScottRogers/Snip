# ADR-0011 — Apply ignore files by kind, then by nesting

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

`Snip.Ignore` decides what `snip find` and `snip search` skip. The acceptance criteria of BL-003 ask for "git's
precedence", but the upstreams add files git does not know, and git has no rule for those. ripgrep's source was
closed (ADR-0003: its licence is not recorded yet), the machine had ripgrep 15.1.0 rather than the pinned
16.0.0, and it had no fd.

## Decision

- The library is an independent implementation, from the documented options and the observed behaviour of
  `rg --files`. It was first measured on ripgrep 15.1.0 only, and measured again on the pinned ripgrep 16.0.0 and
  fd 10.5.2 on 2026-12-21 (BL-036, below).
- The kind of file decides first: custom files (`.fdignore`, `.rgignore`), `.ignore`, `.gitignore`,
  `info/exclude`, git's global excludes, explicit files. A higher kind further up beats a lower kind nearby.
  Within a kind the nearest file decides, and within a file the last matching line. Among git's own files this
  is git's precedence.
- Git's files need a repository (`.git` or `.jj`) unless the caller says otherwise, and then an outer
  repository's files stop at an inner one. When no repository is required, they do not stop.
- A `!` line also keeps a hidden entry.
- ripgrep's quirks are kept: a relative `gitdir:` in a `.git` file starts at the working directory; a line that
  is not UTF-8 ends its file; the case-insensitive switch does not reach explicit files; an unreadable file is
  an error only when it is explicit; errors in the global file are dropped.
- Switches are options and files come through a seam. Errors are data, and each port words them.

## Consequences

Good: each directory's rules are immutable, so a parallel walk shares them without locks. Bad: a caller
has to choose its upstream's rules, and to locate the global excludes file (ADR-0013).

## Amendment, 2026-12-21: `IgnoreOptions.Rules` chooses between the pinned upstreams

Every case of the tests, and random trees, ran on ripgrep 16.0.0 and fd 10.5.2, on Windows and on Linux. Precedence,
nesting and repository boundaries are the same in both. ripgrep's licence is recorded as MIT by now, so the source of
its `ignore` crate was read to find cases to measure.

- **The upstreams differ, so the caller chooses** with one option that is also the globs' (ADR-0009). `Ripgrep16`:
  only unescaped spaces come off a line's end, a lone `!` is no rule, and a line that is not UTF-8 is passed over.
  `BeforeRipgrep16`, the default, suits fd: all trailing white space comes off, a lone `!` keeps everything, and such
  a line ends its file. And when the walk starts above the working directory, global and explicit patterns see the
  working directory itself as an empty path, so `/*` skips it; under `Ripgrep16` they see its full path.
- **Corrected for both:** every byte order mark at a file's start is dropped; global and explicit patterns also apply
  when the walk starts above the working directory and comes into it, or is written `././s` or, on Windows, `w//s`; a
  `commondir` path that does not start with a dot starts at the working directory.
- **Errors, for both:** explicit files' errors come first. A line that is not UTF-8 is an error, kept quiet when it is
  the only one of a file that is not explicit. Bad lines are reported even where the rules do not apply: in git's files
  outside a repository, and above the search root without parent directories.
- **Known and left:** on Unix, fd 10.5.2 also takes `/w` off the front of `/w2/a`; and with parent directories and all
  of git's files off, ripgrep reports no errors from above the search root unless it follows links.
