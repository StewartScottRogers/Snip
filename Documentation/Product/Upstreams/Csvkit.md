# csvkit (`snip csv`)

Upstream: <https://github.com/wireservice/csvkit>, pinned at 2.2.0 in `UpstreamVersions.json`.

## Licence

csvkit is under the MIT licence, confirmed at tag 2.2.0 on 2026-12-17 from:

- `COPYING`: "The MIT License / Copyright (c) 2016 Christopher Groskopf and contributors",
  followed by the MIT permission notice.
- `setup.py`: `license='MIT'` and the classifier "License :: OSI Approved :: MIT License".
- GitHub's licence detection: `MIT`.

csvkit 2.2.0 requires `agate>=1.12.0`, `agate-excel>=0.4.0`, `agate-dbf>=0.2.3`, `agate-sql>=0.7.0`,
`openpyxl`, `sqlalchemy` and `xlrd`. Type inference, CSV reading and writing, `csvlook`'s table and
`csvstat`'s statistics are agate's code, so the oracle pins agate 1.14.2 (ADR-0066), whose
`COPYING` is the MIT licence, "Copyright (c) 2017 Christopher Groskopf and contributors".
agate-excel 0.4.3, agate-dbf 0.2.4 and agate-sql 0.7.3 are MIT by GitHub's detection.

The readers in2csv's `xls`, `xlsx` and `dbf` formats reach were confirmed by BL-155 on 2026-12-18,
before any of their source was read, at the latest release on PyPI that day:

| Library | Version | Licence | Evidence |
|---|---|---|---|
| agate-excel | 0.4.3 | MIT | `COPYING` at tag 0.4.3: "The MIT License / Copyright (c) 2017 Christopher Groskopf and contributors". |
| agate-dbf | 0.2.4 | MIT | `COPYING` at tag 0.2.4: "The MIT License / Copyright (c) 2016 Christopher Groskopf and contributors". |
| openpyxl | 3.1.5 | MIT | `LICENCE.rst` at tag 3.1.5 (foss.heptapod.net): "This software is under the MIT Licence / Copyright (c) 2010 openpyxl"; PyPI `license: MIT`. |
| xlrd | 2.0.2 | BSD | `LICENSE` at tag 2.0.2: a three-clause BSD licence ("Portions copyright © 2005-2009, Stephen John Machin, Lingfo Pty Ltd") and, for earlier work, a four-clause BSD licence from David Giffin whose clauses 3 and 4 ask for the acknowledgment "This product includes software developed by David Giffin <david@giffin.org>." |
| dbfread | 2.0.7 | MIT | `LICENSE` at tag 2.0.7: "The MIT License / Copyright (c) Ole Martin Bjørndalen / UiT The Arctic University of Norway". |

All allow reading and translating their source with their notices kept. BL-155 translated agate-excel's
`from_xlsx`, agate-dbf, openpyxl and dbfread (ADR-0145); their notices are carried in
`Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/CLAUDE.md`. BL-304 translated
xlrd and agate-excel's `from_xls` (ADR-0223): xlrd's notices and acknowledgment are carried there too, with its
full licence text in `Xls/xlrd-LICENSE.txt` beside the code.

The decoders behind CPython's `bz2` and `lzma` modules, which open `.bz2` and `.xz` input, were
confirmed by BL-236 on 2026-12-22, before their source was read:

| Library | Version | Licence | Evidence |
|---|---|---|---|
| bzip2 (libbz2) | 1.0.8 | bzip2-1.0.6 (BSD-style) | `LICENSE` at tag bzip2-1.0.8: "copyright (C) 1996-2019 Julian R Seward. All rights reserved.", and four conditions: keep the notice, do not misrepresent the origin, mark altered versions, do not use the author's name to endorse. |
| XZ Utils (liblzma) | 5.8.4 | 0BSD | `COPYING` at tag v5.8.4: "liblzma is under the BSD Zero Clause License (0BSD)". |

Their notices are carried in `Shared/Decompression/Snip.Decompression.UnitLibrary/CLAUDE.md`, with the decoders (ADR-0234).

The attribution Snip ships is in `Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md`.

### SQLAlchemy

csvsql's `CREATE TABLE` text is agate-sql 0.7.3's `to_sql_create_statement` compiled by SQLAlchemy's
dialect DDL compilers (ADR-0153). csvkit 2.2.0's `setup.py` requires `sqlalchemy` with no version
bound and agate-sql 0.7.3's `setup.py` requires `sqlalchemy>=1.4`, so the release they resolve is the
latest on PyPI. BL-336 confirmed it on 2026-12-18, before any SQLAlchemy source was read, from its
licence file and metadata only:

| Library | Version | Licence | Evidence |
|---|---|---|---|
| SQLAlchemy | 2.1.10 (PyPI's latest on 2026-12-18, uploaded 2026-12-04, not yanked) | MIT | `LICENSE` at tag `rel_2_1_10`: "Copyright 2005-2026 SQLAlchemy authors and contributors <see AUTHORS file>.", followed by the MIT permission notice; PyPI `license_expression: MIT`, `license_files: ["LICENSE"]`. |

The MIT licence allows reading and translating its source. A port that translates SQLAlchemy's source
(the dialect DDL compilers, for `Snip.Csvkit.Agatesql`) must carry, in that project's `CLAUDE.md` and
in the attribution Snip ships, the copyright line "Copyright 2005-2026 SQLAlchemy authors and
contributors <see AUTHORS file>." and the full MIT permission notice from that `LICENSE` file.

SQLAlchemy 2.1's documentation (<https://docs.sqlalchemy.org/en/21/dialects/>, "Included Dialects")
names five built-in dialects: PostgreSQL (`postgresql`), MySQL and MariaDB (`mysql`), SQLite
(`sqlite`), Oracle (`oracle`) and Microsoft SQL Server (`mssql`). csvsql's `--dialect` choices are
`sqlalchemy.dialects.__all__` plus the name of every installed `sqlalchemy.dialects` entry point, so
with only csvkit's own requirements installed they are `mssql`, `mysql`, `oracle`, `postgresql` and
`sqlite`. csvkit's own `docs/scripts/csvsql.rst` shows `duckdb`, `crate` and `ingres` after them,
from third-party dialect packages its author had installed; csvkit does not require those.

## How the port is made

**The port may read csvkit's and agate's source** and translate it to C#, keeping the MIT notices.
csvkit is a Python package, installed with pip; lanes run no Python (ADR-0015), so there is no
pinned binary to measure. The inventory below is read from the 2.2.0 source tag (`csvkit/cli.py`,
`csvkit/utilities/*.py`, `csvkit/exceptions.py`, `csvkit/cleanup.py`, `csvkit/grep.py`,
`csvkit/convert/`, `man/*.1`, `docs/`), and that source, agate 1.14.2 and CPython 3.14's
`argparse` and `csv` modules are the oracle until a binary is supplied (ADR-0066). csvkit's
differential tests run against csvkit 2.2.0 in a Linux container (ADR-0195) and end Inconclusive elsewhere.

## Invocation

csvkit is fourteen executables. `snip csv` takes the executable's name as its first operand and
the executable's own arguments after it (ADR-0067):

```
snip csv csvcut -c 1,3 data.csv      # csvcut -c 1,3 data.csv
```

| Tool | Snip part library | What it does |
|---|---|---|
| `csvclean` | `Snip.Csvkit.Csvclean` | Report and fix common errors in a CSV file. |
| `csvcut` | `Snip.Csvkit.Csvcut` | Filter and truncate CSV files by column. |
| `csvformat` | `Snip.Csvkit.Csvformat` | Convert a CSV file to a custom output format. |
| `csvgrep` | `Snip.Csvkit.Csvgrep` | Search CSV files by column values. |
| `csvjoin` | `Snip.Csvkit.Csvjoin` | SQL-like join of CSV files on columns. |
| `csvjson` | `Snip.Csvkit.Csvjson` | Convert a CSV file to JSON or GeoJSON. |
| `csvlook` | `Snip.Csvkit.Csvlook` | Render a CSV file as a Markdown-compatible fixed-width table. |
| `csvsort` | `Snip.Csvkit.Csvsort` | Sort CSV files by columns. |
| `csvstack` | `Snip.Csvkit.Csvstack` | Stack rows from several CSV files, with a grouping column. |
| `csvstat` | `Snip.Csvkit.Csvstat` | Descriptive statistics per column. |
| `in2csv` | `Snip.Csvkit.In2csv` | Convert csv, dbf, fixed, geojson, json, ndjson, xls, xlsx to CSV. |
| `csvsql` | `Snip.Csvkit.Csvsql` | Generate SQL statements, or run them against a database. Uses `Snip.Csvkit.Agatesql` (CREATE TABLE per dialect), `Snip.Csvkit.Sql` (the SQLite-subset engine) and `Snip.Csvkit.Sqlite` (database files, URLs). |
| `sql2csv` | `Snip.Csvkit.Sql2csv` | Run a SQL query on a database and print the result as CSV. Uses `Snip.Csvkit.Sql` and `Snip.Csvkit.Sqlite`; only `sqlite` databases. |
| `csvpy` | `Snip.Csvkit.Csvpy` | Load a CSV file and drop into a Python shell. Snip loads the file, then reports it embeds no Python interpreter and exits 1. |

ADR-0153 plans the last three, and `snip csv` runs them all. csvsql and sql2csv run over a hand-built SQLite-subset engine (`Snip.Csvkit.Sql`) with database files in `Snip.Csvkit.Sqlite`; other database schemes are refused because Snip never touches the network or loads a driver. csvsql's `CREATE TABLE` text per dialect is `Snip.Csvkit.Agatesql`. csvpy loads its file as csvkit does and then, because Snip runs no Python, reports that no shell can start and exits 1.

What a user of csvsql and sql2csv must know:

- **Only sqlite works.** Any other database scheme ends in csvkit's `ImportError` and exit 1.
- **`--overwrite` follows csvkit and can lose the first table's old rows** when a later step fails: Python's `sqlite3` commits
  the DROP and CREATE that run before the first INSERT by themselves (ADR-0171). Rows a failed run inserted are always undone.
- sql2csv never commits, so its INSERT, UPDATE or DELETE is undone; a CREATE or DROP stays.
- A write runs the triggers of its table or view (ADR-0429). When one of them holds SQL that Snip does not run, such as a window function, the write is refused.
- **Through the MCP server, csvsql and sql2csv only read database files** (ADR-0183), and `in2csv --write-sheets` is refused (ADR-0213); the console and the .NET API write both.

Every tool parses its arguments with CPython's `argparse` (`prog` is the tool's name, so messages
read `csvcut: error: ...`): long options may be abbreviated to any unique prefix
(`--colu` for `--columns`), `-h`/`--help` prints help and exits 0, and options and operands may
be mixed. On Windows (`os.name == 'nt'`) every argument is first passed through `expanduser`,
`expandvars` and a recursive `glob`, and replaced by its matches when there are any.

## Common options

Defined once in `CSVKitUtility._init_common_parser`; a tool's `override_flags` removes some
(listed per tool below). The input file operand `FILE` (optional, `-` or absent for standard
input) is common too.

| Option | Behaviour |
|---|---|
| `-d`, `--delimiter` | Input delimiter character. |
| `-t`, `--tabs` | Input is tab-delimited; overrides `-d`. |
| `-q`, `--quotechar` | Input quote character. |
| `-u`, `--quoting` | Input quoting style, an integer in `0 1 2 3` (minimal, all, non-numeric, none). |
| `-b`, `--no-doublequote` | Quotes are not doubled in the input. |
| `-p`, `--escapechar` | Input escape character. |
| `-z`, `--maxfieldsize` | Integer: largest field the reader accepts. |
| `-e`, `--encoding` | Input encoding; default the whole of `PYTHONIOENCODING`, any `:errors` part and an empty value included (ADR-0527), else `utf-8-sig`. Decodes files and piped standard input; input a host gives as text is taken as it is (ADR-0533). |
| `-L`, `--locale` | Locale of formatted numbers; default `en_US`. |
| `-S`, `--skipinitialspace` | Ignore whitespace after the delimiter. |
| `--blanks` | Do not convert `""`, `na`, `n/a`, `none`, `null`, `.` to NULL. |
| `--null-value` | One or more extra values converted to NULL (`nargs='+'`). |
| `--date-format` | `strptime` date format. |
| `--datetime-format` | `strptime` datetime format. |
| `--no-leading-zeroes` | Do not infer a number from a value with leading zeroes. |
| `-H`, `--no-header-row` | No header row; columns are named `a`, `b`, `c`, ... |
| `-K`, `--skip-lines` | Integer: lines to skip before the header row; default 0. |
| `-v`, `--verbose` | Print full tracebacks on error. |
| `-l`, `--linenumbers` | Insert a `line_number` column at the front of the output. |
| `--add-bom` | Write a UTF-8 byte-order mark before the output. |
| `--zero` | Zero-based column numbers. |
| `-V`, `--version` | Print `<tool> 2.2.0` and exit 0. |
| `-h`, `--help` | Print argparse's help and exit 0. |

Tools that infer types (csvjoin, csvjson, csvlook, csvsort, csvstat, in2csv, csvsql, csvpy) add
`-y`, `--snifflimit` (bytes of dialect sniffing, default 1024, `0` disables it) and `-I`,
`--no-inference` (disable type inference).

Column lists (`-c`, `-C`, `csvjson -k`, `--lat` and so on) take comma-separated names, 1-based
indices (0-based with `--zero`) or ranges `3-5` (`parse_column_identifiers`); an unknown name
raises `ColumnIdentifierError`.

## Options per tool

| Tool | Removes common | Own options |
|---|---|---|
| `csvclean` | `-L`, `--blanks` group | `--length-mismatch`, `--empty-columns`, `-a`/`--enable-all-checks`, `--omit-error-rows`, `--label LABEL` (`-` for the file name or `stdin`), `--header-normalize-space`, `--join-short-rows`, `--separator` (default newline), `--fill-short-rows`, `--fillvalue` |
| `csvcut` | `-L`, `--blanks` group | `-n`/`--names`, `-c`/`--columns`, `-C`/`--not-columns`, `-x`/`--delete-empty-rows` |
| `csvformat` | `--blanks` group | `-E`/`--skip-header`, `-D`/`--out-delimiter`, `-T`/`--out-tabs`, `-A`/`--out-asv`, `-Q`/`--out-quotechar`, `-U`/`--out-quoting` (0-3), `-B`/`--out-no-doublequote`, `-P`/`--out-escapechar`, `-M`/`--out-lineterminator` |
| `csvgrep` | `-L`, `--blanks` group | `-n`/`--names`, `-c`/`--columns`, `-m`/`--match`, `-r`/`--regex`, `-f`/`--file`, `-i`/`--invert-match`, `-a`/`--any-match` |
| `csvjoin` | the single `FILE` (takes `FILE ...`, default `-`) | `-c`/`--columns`, `--outer`, `--left`, `--right`, `-y`, `-I` |
| `csvjson` | none | `-i`/`--indent`, `-k`/`--key`, `--lat`, `--lon`, `--type`, `--geometry`, `--crs`, `--no-bbox`, `--stream`, `-y`, `-I` |
| `csvlook` | none | `--max-rows`, `--max-columns`, `--max-column-width`, `--max-precision`, `--no-number-ellipsis`, `-y`, `-I` |
| `csvsort` | none | `-n`/`--names`, `-c`/`--columns`, `-r`/`--reverse`, `-i`/`--ignore-case`, `-y`, `-I` |
| `csvstack` | the single `FILE` (takes `FILE ...`), `-L`, `--blanks` group | `-g`/`--groups`, `-n`/`--group-name`, `--filenames` |
| `csvstat` | none | `--csv`, `--json`, `-i`/`--indent`, `-n`/`--names`, `-c`/`--columns`, `--type`, `--nulls`, `--non-nulls`, `--unique`, `--min`, `--max`, `--sum`, `--mean`, `--median`, `--stdev`, `--len`, `--max-precision`, `--freq`, `--freq-count`, `--count`, `--decimal-format` (default `%.3f`), `-G`/`--no-grouping-separator`, `-y`, `-I` |
| `in2csv` | the common `FILE` (its own `FILE`) | `-f`/`--format` (`csv dbf fixed geojson json ndjson xls xlsx`), `-s`/`--schema`, `-k`/`--key`, `-n`/`--names`, `--sheet`, `--write-sheets`, `--use-sheet-names`, `--reset-dimensions`, `--encoding-xls`, `-y`, `-I` |
| `csvsql` | the single `FILE` (takes `FILE ...`) | `-i`/`--dialect`, `--db`, `--engine-option`, `--query`, `--insert`, `--prefix`, `--before-insert`, `--after-insert`, `--sql-delimiter`, `--tables`, `--no-constraints`, `--unique-constraint`, `--no-create`, `--create-if-not-exists`, `--overwrite`, `--db-schema`, `--chunk-size`, `--min-col-len`, `--col-len-multiplier`, `-y`, `-I` |
| `sql2csv` | every input option but `-v`, `-l` | `--db` (default `sqlite://`), `--engine-option`, `--execution-option`, `FILE` (a SQL file), `--query`, `-e`/`--encoding` (default `utf-8`), `-H`/`--no-header-row` |
| `csvpy` | `-l`, `--zero`, `--add-bom` | `--dict`, `--agate`, `--no-number-ellipsis`, `-y`, `-I` |

## Exit codes

| Code | When |
|---|---|
| 0 | Success; `-h`, `--help`, `-V`, `--version`; `-n`/`--names` listings. |
| 1 | An uncaught exception. csvkit's handler writes `<ExceptionType>: <message>` to standard error (with `-v`, Python's full traceback), or for a `UnicodeDecodeError`: `Your file is not "<encoding>" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.` Also `csvclean` when it found an error (after writing the error rows as CSV to standard error). |
| 2 | An argparse error: `usage: <tool> ...` then `<tool>: error: <message>` on standard error. Raised for an unknown or ambiguous option, a bad `type=int` or `choices` value, and each tool's own `argparser.error` checks (for example `csvgrep`: `You must specify at least one column to search using the -c option.`; `csvclean`: `No checks or fixes were enabled. See available options with: csvclean --help`; `csvstat`: `Only one operation argument may be specified (--mean, --median, etc).`; csvjoin, csvjson, csvlook, csvsort, csvstat, csvsql: `You must provide an input file or piped data.` when standard input is a terminal and no file is given). |

SIGPIPE is restored to its default, so a closed pipe ends the tool without a message. With no
file and standard input a terminal, csvclean, csvcut, csvformat, csvgrep, csvjson (when it
streams, with `--stream`) and csvstack write `No input file or piped data provided. Waiting for standard input:`
to standard error and read on.

## Environment variables

| Variable | Read by | Effect |
|---|---|---|
| `PYTHONIOENCODING` | `cli.py` | Default for `-e`/`--encoding` (else `utf-8-sig`). |
| `COLUMNS` | CPython `argparse` | Width `-h` help and usage lines wrap to (`shutil.get_terminal_size`). |
| `NO_COLOR`, `FORCE_COLOR`, `PYTHON_COLORS`, `TERM` | CPython 3.14 `argparse` (`_colorize`) | Whether `-h` help and usage messages are coloured; colour needs a terminal unless forced. |
| `USERPROFILE` (else `HOMEDRIVE` and `HOMEPATH`), `USERNAME` and any `%VAR%`/`$VAR` | `_expand_args`, Windows only | `~` and variable expansion of every argument. |

csvkit reads no configuration file.
