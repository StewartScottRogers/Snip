# Snip.Gdu.Analysis.UnitLibrary

Chooses and orders what gdu's non-interactive mode prints for a scanned tree: the root's children (by gdu's sort settings and `--reverse-sort`), the top N largest files (`--top`), the items to a depth (`--depth`) or the total (`--summarize`). Returns entries (item, display path, depth), each made when it is asked for (ADR-0363): never collect a listing into a list, as its paths can be far larger than the tree. `Snip.Gdu.Report` formats them. Totals and hard-link accounting are the scanner's (`DiskUsageTotals`). Part of the gdu port behind `snip disk`; decisions in ADR-0044.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

Translated from gdu 6.0.0 (MIT, see `Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md`). `NaturalOrder` translates `Compare` from github.com/maruel/natural v1.3.0, under the Apache License 2.0 (confirmed from its `LICENSE` at tag v1.3.0; no `NOTICE` file). Whatever ships this library carries, beside gdu's notice, this notice and the Apache License 2.0 text:

> Copyright 2018 Marc-Antoine Ruel
