# Snip.Eza.Tree.UnitLibrary

Recursive --tree and --recurse traversal and layout. Part of the eza port behind `snip list`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- `EzaTreeWalker` and `EzaRecursionWalker` walk one argument each over an `IEzaDirectorySource`; each
  directory's entries go through `EzaEntryFilter` then `EzaEntrySorter`. Drawing names, colours and the long
  view stays with Snip.Eza.Render; ordering several arguments stays with the command. ADR-0074 records every
  measured rule.
- Join a directory and an entry's name with `EzaChildPath.Join`, never `Path.Join`: below a drive alone (`C:`) no
  separator comes between them (ADR-0493).
- Measured on eza 0.23.5: `--tree -L N` shows entries down to depth N; `--recurse -L N` lists a directory
  below the argument only when its path as listed, `.` not counted, has fewer than N components (the argument's own count). Links are walked into only with `--follow-symlinks`, and eza then follows a
  loop until `-L` stops it; without `-L` Snip stops at a link back into the walk (eza never stops).
- Never run eza with `--follow-symlinks` and no `-L` on a tree with a link loop: it does not return.
