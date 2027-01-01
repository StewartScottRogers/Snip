# Snip.Eza.Code.UnitLibrary

Lines-of-code counting: the `--code` table and the `--loc` columns. Part of the eza port behind `snip list`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- eza is EUPL-1.2: never read its source. eza 0.23.5 counts with its own code (its binary names no counting library),
  so every rule here is measured from the pinned binary (ADR-0201). Measure a language, token or layout before changing it.
- `Counting/` names a file's language and counts its lines; `Walking/` finds the files of a path and what git ignores;
  `Rendering/` draws the table and the long view's cells. `CodeCounter` is what `Snip.Eza.UnitLibrary` calls; it stops a cancelled count at the next entry, file or line (ADR-0589).
- eza's Windows and Unix builds read `.gitignore` differently and only the Windows build groups digits. Both answers are
  chosen by a `windows` argument, never by the running platform, so tests pin both everywhere.
