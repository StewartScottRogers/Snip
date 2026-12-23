# ADR-0223: in2csv reads xls by hand as xlrd does, with bounds on damaged files

- Status: Accepted
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-304)

## Context

ADR-0145 left in2csv's xls format answering `NotImplementedError`. csvkit 2.2.0 reads it with agate-excel 0.4.3's
`from_xls` over xlrd 2.0.2, whose licences `Documentation/Product/Upstreams/Csvkit.md` records. An xls file is BIFF
records inside an OLE2 compound file, both full of offsets, counts and chains that a damaged or hostile file can set
to anything. xlrd trusts several of them: some files make it loop for ever, take exponential time or fill the memory.

The real in2csv 2.2.0 now runs in the container of ADR-0195, so output is measured there and not only cited.

## Decision

- **`Xls/` translates xlrd's path from the file to a cell**: `compdoc.py`, and the parts of `book.py`, `sheet.py`,
  `formatting.py`, `biffh.py` and `xldate.py` that decide which cells there are, their values and which numbers are
  dates; then `table_xls.py`. BIFF5, 7 and 8 (Excel 5.0 and later) are read.
- **Errors keep Python's type and message**, those of `struct`, `list` and `bytes` included, because in2csv prints them.
- **xlrd's log goes to standard output before the CSV**, since its default `logfile` is `sys.stdout`.
- **`--write-sheets` creates its files through the seam xlsx uses**, so `SideEffectGate` refuses them through the MCP
  server (ADR-0213).
- **Every chain, offset and count is bounded.** Where xlrd has no bound, snip ends in an error of its own, exit 1:

| In the file | xlrd | snip |
|---|---|---|
| A chain of short sectors that loops | never ends | `CompDocError: ... corruption: the sector chain loops` |
| Directory entries that link to one entry many times | exponential time | `CompDocError: directory corruption: entries are linked more than once` |
| A shared string with a negative phonetic size | reads the same bytes again for every string counted | `XLRDError: SST corruption: a string's phonetic size is negative` |
| Many sheets at one position | reads all of it for every sheet | `MemoryError` past 8 times the file's length plus 16 MiB of records |
| Cells in far corners of many sheets | fills every row in memory | `MemoryError` past 2^25 cells (two full BIFF8 sheets) in one table read, or 2^29 characters |

## Differences that remain

BL-588 takes the first; BL-589 the next three.

- BIFF2 to BIFF4 end in `NotImplementedError: snip csv cannot read xls files from before Excel 5.0 yet`.
- After a `CompDocError`, agate-excel tries again with the olefile library, which can read some files xlrd refuses.
  olefile's licence is not recorded, so its source is not read; snip reports xlrd's error. The tables xlrd prints
  before some of those errors are not printed either.
- Records that csvkit never uses (defined names, hyperlinks, objects, notes, panes) are passed over, so a
  damaged one does not raise the error or print the warning xlrd gives.
- A `DIMENSIONS` record after cells starts the sheet again; Excel writes it before them.
- The text of a `UnicodeDecodeError`, which only `-v` prints, is .NET's.

## Consequences

- `snip csv in2csv book.xls`, `-n`, `--sheet`, `--write-sheets`, `--use-sheet-names` and `--encoding-xls` give
  csvkit's bytes for files of Excel 5.0 and later.
- A genuine workbook with more than two full sheets' worth of cells in one `--write-sheets` call is refused.
- ADR-0145's and ADR-0127's `NotImplementedError` for xls no longer applies.
