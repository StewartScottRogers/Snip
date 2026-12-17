# Snip.Fd.Filters.UnitLibrary

Entry filters: name pattern, extension, type, size, modification time, owner. Part of the fd port behind `snip find`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

Ported so far (BL-007): `NamePattern` (regex, `-g`, `-F`, smart case), `ExtensionFilter` (`-e`),
`TypeFilter` (`-t`), `SizeConstraint` (`-S`), `TimeConstraint` and `HumanDuration`
(`--changed-within`, `--changed-before`), combined by `EntryFilter`. The owner filter (`-o`) is
not ported yet. Filters judge a `FilterEntry` the command fills; they never touch the disk
(ADR-0016). Use plain static `Regex` fields, not `[GeneratedRegex]`: generated code counts
against the coverage gate.
