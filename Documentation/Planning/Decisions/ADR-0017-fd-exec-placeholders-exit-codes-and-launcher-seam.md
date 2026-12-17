# ADR-0017 — fd's --exec and --exec-batch: placeholders on the path's text, fd's exit rule, and a launcher seam

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

BL-009 ports fd 10.5.2's `-x`/`--exec` and `-X`/`--exec-batch` into `Snip.Fd.Exec.UnitLibrary`.
Units must never start a process, and fd's placeholders follow Rust's `Path` methods, which .NET
does not have.

## Decision

Measured on the pinned fd 10.5.2 (Windows) and pinned in `Snip.Fd.Exec.UnitTests`:

- **Placeholders work on the path's text.** `{}` is the path as found; `{/}` its last component
  (the whole path for a root, `.` or `..`); `{//}` its parent as written (`./docs\readme.md` gives
  `./docs`, a bare name gives `.`); `{/.}` the file name without its last extension (a leading dot is
  not one); `{.}` the parent and that stem joined with the platform's separator, with a leading `./`
  removed (`./docs/readme.md` gives `docs\readme` on Windows). `FdPathSyntax` names the separators, so
  every platform's answer is tested on every platform.
- **`--path-separator`** replaces every separator (both slashes on Windows) inside placeholder output,
  never in literal text.
- **Templates:** `{{` and `}}` are literal braces; any other brace is literal. A command with no
  placeholder gets `{}` appended. A batch command with more than one placeholder, or whose program is
  one, is refused with fd's usage message (`FdExecTemplateException`, exit 2 for the caller). In a
  batch, the argument holding the placeholder repeats once per path in place.
- **Running and exit codes:** `-x` runs each path's commands in order, stops that path at its first
  failure, and runs paths in parallel up to `--threads`. `-X` runs the batches (`--batch-size`, 0 for
  one batch) in order and every command for each batch, even after a failure; no results, no runs.
  fd exits 0 when every command exits 0 and 1 otherwise (`-x cmd /c exit 3` exits 1). A program not
  found prints `[fd error]: Command not found: "<program>"` (quoted as Rust's `Debug` quotes) and one
  that cannot start prints `[fd error]: Problem while executing command: <OS message>`.
- **Seam:** `IFdCommandLauncher` starts a command and reports `FdCommandOutcome`; it owns the
  command's output. The real process launcher, fd's output buffering per job, and splitting a batch
  by the platform's command-line length limit are follow-up work (their own task), as they need an
  integration test project.

## Consequences

The exec rules are fully unit tested without processes. Rust's normalisation of interior `.`
components (`a/./b`) is not reproduced; fd's walk never produces such paths.
