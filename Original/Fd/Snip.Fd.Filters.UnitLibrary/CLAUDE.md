# Snip.Fd.Filters.UnitLibrary

Entry filters: name pattern, extension, type, size, modification time, owner. Part of the fd port behind `snip find`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

Ported so far (BL-007): `NamePattern` (regex, `-g`, `-F`, smart case), `ExtensionFilter` (`-e`),
`TypeFilter` (`-t`), `SizeConstraint` (`-S`), `TimeConstraint` and `HumanDuration`
(`--changed-within`, `--changed-before`), combined by `EntryFilter`. BL-910: what .NET's linear engine refuses or gets wrong is matched by `SimulatedPattern` in `Snip.RustRegex`, never by .NET's backtracking engine (ADR-0495). BL-935: where case is ignored, `NamePattern` writes all forms of each letter into the expression, and `ExtensionFilter` folds names, with the table in `Snip.RustRegex` (ADR-0501); never `IgnoreCase` or `OrdinalIgnoreCase` for names. BL-842: `NamePattern` refuses a pattern past fd's depth and size limits before compiling it (ADR-0373, ADR-0486). BL-043: `OwnerFilter` and `OwnerCheck` (`-o`), resolving names
through `IAccountLookup`; `UnixAccountLookup` calls libc and is excluded from coverage (ADR-0019). Filters judge a `FilterEntry` the command fills; they never touch the disk
(ADR-0018). Use plain static `Regex` fields, not `[GeneratedRegex]`: generated code counts
against the coverage gate.
