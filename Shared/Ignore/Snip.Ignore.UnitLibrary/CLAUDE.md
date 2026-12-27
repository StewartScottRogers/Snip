# Snip.Ignore.UnitLibrary

Ignore rules as fd and ripgrep apply them: the upstream's own files (`.fdignore`, `.rgignore`), `.ignore`,
`.gitignore`, `.git/info/exclude`, git's global excludes, explicit files, hidden entries, parent directories.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- A walk calls `IgnoreDirectory.OpenRoot`, then `OpenChild` for each directory it descends into, and
  `IsSkipped` (or `Match`) for each entry. Instances never change, so threads share them.
- Precedence, the repository boundary and the quirks kept on purpose are in ADR-0011.
- ripgrep 16.0.0 and fd 10.5.2 read some lines differently: the caller picks with `IgnoreOptions.Rules`, and with
  the same value for `GitGlobalExcludesFile.Locate`. The default is fd's.
- Every switch is in `IgnoreOptions`; files are read only through `IIgnoreFileSystem`. The library reads no
  environment variable or current directory: the caller passes them in.
- A file that was found is read with `ReadFile`, which passes over a pipe or a device; one that the caller named with
  `ReadNamedFile`, which reads it (ADR-0383). A wrapper of `IIgnoreFileSystem` must pass both on, and `FindRealPath` too.
- `AccountHomeDirectory.Find` is the home directory for a caller whose variable names none.
- `GitGlobalExcludesFile.Locate` finds git's global excludes file as ripgrep and fd do, not as git does (ADR-0013).
  The caller puts its answer in `IgnoreOptions.GlobalGitIgnoreFile`.
- The directories above a search root are those of its real path, links followed and names in the letter case on disk, asked once per
  root with `IIgnoreFileSystem.FindRealPath` (ADR-0430). The root's own files, those below it and every path shown keep the path as given.
- `OpenRoot`'s `directoryPath` is the folder to read when the system reaches another than the search root's text names (ADR-0494).
- `IgnoreFileError` carries the facts; a port builds its upstream's text from them.
- This is an independent implementation. ripgrep's recorded licence, MIT, allows reading its source (ADR-0003).
- Behaviour was measured on ripgrep 16.0.0 and fd 10.5.2, on Windows and on Linux. Measure both before changing it.
