# Snip.Eza.Sorting.UnitLibrary

Sort and filter orders for listings. Part of the eza port behind `snip list`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Pure over `EzaEntry` records: no disk access. Filter with `EzaEntryFilter`, then order with
  `EzaEntrySorter.Sort`. ADR-0046 records every measured rule.
- Sorts stay stable; `-r` negates the comparison (ties keep directory order) and directory grouping is not
  reversed.
- Every order a test pins was measured on the pinned eza 0.23.5 binary; measure before changing one. Run eza
  with an explicit path and stdin from `/dev/null`: with no path and a non-terminal stdin it reads names from
  stdin and waits.
