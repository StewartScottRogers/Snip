# Snip.Csvkit.Csvsql.UnitLibrary

csvkit 2.2.0's csvsql: its arguments, `main`'s checks and, with no connection (no `--db` and no `--query`),
one `CREATE TABLE` per input file in `--dialect` (ADR-0153). Part of the csvkit port behind `snip csv`. The
entry point is `CsvsqlTool.Run(arguments, standardInput, standardOutput, standardError)`, returning the exit code.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source

Translated from csvkit 2.2.0's `csvkit/utilities/csvsql.py` and `csvkit/cli.py` (`run`, `_open_input_file`,
`get_column_types`), with agate 1.14.2's `table/from_csv.py` and `Table.__len__`, all MIT (see
`Snip.Csvkit.UnitLibrary/CLAUDE.md`). `DIALECTS` is SQLAlchemy 2.1.10's `dialects.__all__` (MIT, BL-336). No
csvkit binary runs in a lane (ADR-0066), so every pinned output is a unit test citing the source line or
csvkit's own `tests/test_utilities/test_csvsql.py`.

## Parts

- `CsvsqlArguments`: the parser (`override_flags = ['f']`, so `-l`, `--add-bom` and `--zero` stay; `FILE ...`
  with default `-`; `--query`, `--prefix` and `--engine-option` use argparse's `append`) and `FindArgumentError`,
  `main`'s `argparser.error` checks in csvkit's order.
- `CsvsqlOptions`: what `main` reads, after lines 115-117 (`--query` without a non-empty `--db` connects to
  `sqlite:///:memory:` and turns `--insert` on). Python truthiness: an empty `--db`, `--tables`,
  `--unique-constraint`, `--before-insert` or `--after-insert`, and `--chunk-size 0`, count as absent.
- `CsvsqlInputs`: every `FILE` opened lazily; standard input is one object, so only the first `-` reads it and
  each later `-` is read at end of file (agate then warns that sniffing failed, as csvkit does).
- `CsvsqlTableReader`: `agate.Table.from_csv` with csvsql's arguments (ADR-0151).
- `CsvsqlTool`: argparse (exit 2), the BOM, the terminal check, the checks (exit 2), the opens, then either the
  connection runner or the statements. A table with no rows prints nothing (`if table:`). Table names come from
  `Snip.Csvkit.Agatesql`'s `CsvsqlTableNames`, the text from its `AgateSqlCreateStatement`.
- `IConnectionRunner` and `CsvsqlConnectionRun`: the connection branch's seam. `Execution/` is BL-332's
  folder; until it lands, `CsvsqlConnectionRunners.Default` is `NotYetPortedConnectionRunner`, which writes
  `snip csv csvsql: --db, --query and --insert are not yet ported from csvkit.` and exits 2.

## Known gaps

- `--dialect` accepts all five of csvkit's choices, but `Snip.Csvkit.Agatesql` registers only `sqlite` (and
  the default) until BL-328 and BL-329 land; another dialect ends in `NoSuchModuleError` (exit 1).
- csvkit's Windows glob expansion of arguments (`_expand_args`) is BL-224's.
