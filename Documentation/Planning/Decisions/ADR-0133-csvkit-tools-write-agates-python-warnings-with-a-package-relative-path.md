# ADR-0133: csvkit tools write agate's Python warnings with a package-relative path

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-149)

## Context

csvjoin reads its files through agate's `Table.from_csv`, which warns on standard error through
CPython's `warnings` module: `RuntimeWarning: Error sniffing CSV dialect: ...` when the sniffer finds
no delimiter (common for a one-column file), `UnnamedColumnWarning` and `DuplicateColumnWarning` from
`utils.deduplicate`, and `Column names not specified` from `Table.__init__` (which csvkit ignores
under `-H`). CPython's default `formatwarning` writes
`<filename>:<lineno>: <Category>: <message>` and then the source line, indented by two spaces. The
filename is the absolute path of the agate module on the machine running csvkit
(`/usr/lib/python3/site-packages/agate/utils.py`, a virtualenv's, a Windows user's), so no single
byte sequence is upstream's. No csvkit binary runs in a lane to measure one either (ADR-0066).

## Decision

A csvkit tool writes each warning as CPython formats it, with the filename taken from the package
directory down (`agate/utils.py`, `agate/table/from_csv.py`): the part every installation shares.
The line number and source line are agate 1.14.2's at the frame `stacklevel` selects. As CPython's
default action does, a warning is shown once per message, category and line within a run.

## Consequences

A script that matches the category and message (`DuplicateColumnWarning: Column name "a" ...`) sees
what csvkit writes; one that compares standard error byte for byte against a particular installation
sees the install prefix missing. `Snip.Csvkit.Csvjoin.UnitLibrary`'s `PythonWarnings` and
`PythonWarningSite` implement this; other csvkit tools that read through `Table.from_csv` follow it.
