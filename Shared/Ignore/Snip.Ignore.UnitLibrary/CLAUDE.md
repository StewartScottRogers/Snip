# Snip.Ignore.UnitLibrary

Ignore rules as fd and ripgrep apply them: the upstream's own files (`.fdignore`, `.rgignore`), `.ignore`,
`.gitignore`, `.git/info/exclude`, git's global excludes, explicit files, hidden entries, parent directories.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- A walk calls `IgnoreDirectory.OpenRoot`, then `OpenChild` for each directory it descends into, and
  `IsSkipped` (or `Match`) for each entry. Instances never change, so threads share them.
- Precedence, the repository boundary and the quirks kept on purpose are in ADR-0011.
- Every switch is in `IgnoreOptions`; files are read only through `IIgnoreFileSystem`. The library reads no
  environment variable or current directory: the caller passes them in.
- `GitGlobalExcludesFile.Locate` finds git's global excludes file as ripgrep does, not as git does (ADR-0013).
  The caller puts its answer in `IgnoreOptions.GlobalGitIgnoreFile`.
- The caller resolves symbolic links in the search root if the
  directories above the link's target are the ones that should count.
- `IgnoreFileError` carries the facts; a port builds its upstream's text from them.
- This is an independent implementation: do not read or translate ripgrep's source unless its recorded
  licence allows it (ADR-0003).
- Behaviour was measured on ripgrep 15.1.0, not the pinned 16.0.0, and not on fd at all. It is provisional
  until the follow-up task "Re-measure Snip.Ignore on the pinned ripgrep 16.0.0 and fd 10.5.2" is done.
