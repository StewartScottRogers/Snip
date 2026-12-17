# ADR-0012 — An unclosed character class is literal in ignore files only

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

In an ignore file, ripgrep takes a `[` that no `]` closes as an ordinary character; `rg -g 'a['` rejects the
same glob. This was measured on ripgrep 15.1.0 with `rg --files --ignore-file`, and is provisional in the
way ADR-0009 describes until BL-035 measures the pinned 16.0.0.

## Decision

- `GlobOptions.UnclosedClassIsLiteral` turns the behaviour on. It is off by default, and
  `GitignoreGlob.Parse` sets it.
- Only the `[` becomes literal. What follows is read as glob syntax, so `a[*` matches any name that starts
  with `a[`.
- After one unclosed `[`, every later `[` is literal without being read as a class first. 15.1.0 accepts
  `[[-z-a` yet rejects `[-z-a` for its range, which shows the same rule; it also keeps compiling linear in
  the glob's length.
- An invalid range met while looking for the `]` is still an error, as in 15.1.0: `[z-a` is rejected.

## Consequences

Good: such an ignore-file line skips the same files as in ripgrep, with no error reported. Bad: a caller that
builds an ignore-style glob through `Glob` itself must set the option.
