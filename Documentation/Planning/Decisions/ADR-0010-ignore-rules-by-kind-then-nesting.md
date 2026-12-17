# ADR-0010 — Apply ignore files by kind, then by nesting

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
  `rg --files`. **It was measured on ripgrep 15.1.0, not the pinned release, and not on fd.** The follow-up task
  "Re-measure Snip.Ignore on the pinned ripgrep 16.0.0 and fd 10.5.2" repeats the measurements.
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

Good: each directory's rules are immutable, so a parallel walk shares them without locks. Bad: differences
between 15.1.0 and 16.0.0, or between ripgrep and fd, stay unseen until the follow-up is done. Locating the
global excludes file is left to the caller until its own task lands.
