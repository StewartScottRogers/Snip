# Snip.Csvkit.Sqlite.UnitTests

Unit tests for `Snip.Csvkit.Sqlite.UnitLibrary`, in the same folders (`Reading/`, `Writing/`).

Follow the root CLAUDE.md and `Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md`. Keep this project's own rules here, at most
8,192 characters.

- `Reading/SqliteFileBuilder` builds database files byte by byte from fileformat2.html and shares no code with the library,
  so a misreading of the page cannot hide on both sides. Never commit a database file.
- `Reading/DatabaseFiles` reads a built file, shows its rows as `typeof:value`, and patches bytes to make corrupt files.
- Expected values cite a section of fileformat2.html; a message the page does not give says "observed" (sqlite3 3.50.4).
- `Writing/MemorySqliteFileStore` is the file seam: `Before["Move"]` runs, and may throw, before that step.
- `Writing/IndexTreeWalker` reads index b-trees, which the library never does, and checks their shape.
- `Writing/PointerMapWalker` walks every tree and chain and checks each pointer-map entry and where the roots are (1.8).
