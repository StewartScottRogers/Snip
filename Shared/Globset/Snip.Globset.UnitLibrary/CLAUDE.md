# Snip.Globset.UnitLibrary

Glob matching as fd and ripgrep use it: gitignore-style globs, globsets matched together, case rules.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- `Glob` matches one glob, `GlobSet` several, and `GitignoreGlob` one ignore-file pattern with
  gitignore's anchoring and directory-only rules. `GlobCompiler` turns a glob into a `GlobProgram`.
- Matching is on UTF-8 bytes, so `?` and `[...]` match one byte, not one character (ADR-0009).
- Paths are separated by `/` on every platform; callers convert before they call.
- `GlobSyntaxException.Message` is Snip's wording, never upstream's. A port builds its upstream's text from
  the exception's properties.
- This is an independent implementation: do not read or translate ripgrep's source unless its recorded
  licence allows it (ADR-0003).
- Behaviour the globset documentation leaves open was measured on ripgrep 15.1.0, not the pinned 16.0.0.
  It is provisional until the follow-up task "Re-measure Snip.Globset on the pinned ripgrep 16.0.0" is done.
