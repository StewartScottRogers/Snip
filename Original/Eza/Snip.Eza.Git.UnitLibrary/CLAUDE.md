# Snip.Eza.Git.UnitLibrary

Git status columns read from the repository index and working tree. Part of the eza port behind `snip list`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- Never read eza's source: measure the pinned binary (ADR-0003). The statuses are ADR-0059's, ADR-0065's and ADR-0326's.
- Whoever made the listed folder chose what its `.git` holds. Read a file there only through `GitFileReader`, and follow a path a file
  there names only through `GitPathInRepository`. Bound every count, size and depth; throw `InvalidDataException` past it.
- Never run anything a configuration names.
