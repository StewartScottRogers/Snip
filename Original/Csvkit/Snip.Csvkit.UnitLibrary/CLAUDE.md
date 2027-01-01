# Snip.Csvkit.UnitLibrary

`snip csv`: the csvkit port's command (https://github.com/wireservice/csvkit). Wiring only: it composes the Csvkit part libraries beside it and returns csvkit's own exit codes. Packed as `Snippy.Csvkit`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

csvkit 2.2.0 is under the MIT licence, confirmed on 2026-12-17 from `COPYING` ("The MIT License / Copyright (c) 2016 Christopher Groskopf and contributors") and `setup.py` (`license='MIT'`, classifier "License :: OSI Approved :: MIT License") at tag 2.2.0 (ADR-0003). GitHub's detection agrees (`MIT`). Much of csvkit's behaviour lives in agate, which csvkit 2.2.0 requires (`agate>=1.12.0`); the oracle pins agate 1.14.2 (ADR-0066), MIT, "Copyright (c) 2017 Christopher Groskopf and contributors". agate-excel 0.4.3, agate-dbf 0.2.4 and agate-sql 0.7.3 are MIT too (GitHub's detection); a part task that reads openpyxl or xlrd confirms that library's licence first.

**The port may read csvkit's and agate's source** and translate it to C#: the MIT licence allows copying, modifying and merging, provided the copyright notice and permission notice go with all copies or substantial portions. Evidence in `Documentation/Product/Upstreams/Csvkit.md`.

Whatever ships code derived from csvkit or agate carries both notices and the MIT permission text:

> snip csv is a C# port of csvkit 2.2.0 and agate 1.14.2.
> csvkit - Copyright (c) 2016 Christopher Groskopf and contributors. Licensed under the MIT License.
> agate - Copyright (c) 2017 Christopher Groskopf and contributors. Licensed under the MIT License.
> SQLAlchemy - Copyright 2005-2026 SQLAlchemy authors and contributors <see AUTHORS file>. Licensed under the MIT License (full notice in `Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/CLAUDE.md`).

## Oracle

csvkit is a Python package and lanes run no Python (ADR-0015), so its behaviour is read from the 2.2.0 tag's source, agate 1.14.2's source and CPython 3.14's `argparse` and `csv` (ADR-0066), and measured in a Linux container by `Sandbox/upstream-containers/Test-CsvkitAndDuff.ps1` (ADR-0195); elsewhere its differential tests end Inconclusive. `snip csv` takes the csvkit tool's name as its first operand: `snip csv csvcut -c 1 data.csv` (ADR-0067).

## Wiring

`CsvkitCommand` takes the first operand as the tool's name and runs the part registered for it in `CsvkitTools.ByName`, one line per tool (a `CsvkitToolRun` delegate); every one of the fourteen is ported. No tool, or an unknown name, writes `CsvkitToolUsage`'s usage line and an argparse-style error to standard error and exits 2. A real run's surroundings come from `CsvkitProcessEnvironment` (process environment, real disk, and a terminal only when the invocation holds the console's own streams, standard input also when a host gives `NoStandardInputReader`, ADR-0584); tests inject their own through the internal constructor. On Windows `CsvkitCommand` expands the tool's arguments once, before the tool runs (`WindowsArgumentExpander`, ADR-0175); a tool never expands its own. `PythonStartupEncoding` stops every tool when `PYTHONIOENCODING` names an encoding Python cannot start with (ADR-0527). `CsvkitAiHelp` is `snip --ai-help csv`: change it whenever a tool or option is wired. A tool opens files only through `CsvkitToolEnvironment.OpenFile`, which the command makes stop when the run is cancelled (ADR-0589).

`CsvkitCommand.WithReadOnlyDatabaseFiles()` is the command the MCP server serves: csvsql and sql2csv get a `ReadOnlySqliteFileStore`, so they never create or change a database file (ADR-0183). A tool that comes to write database files must take the `databaseFiles` its `CsvkitToolRun` is given. The console and the .NET API have the real disk.
