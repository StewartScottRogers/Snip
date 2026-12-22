---
id: BL-456
title: Word SQL errors as SQLAlchemy's StatementError does, with the statement, parameters and link
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-330, BL-448]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Errors, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Errors, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Loading, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Loading, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Compiling/PythonStringRepr.cs, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Compiling/PythonStringReprTests.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Snip.Csvkit.Agate.UnitLibrary.csproj]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-456 — Word SQL errors as SQLAlchemy's StatementError does, with the statement, parameters and link

## Goal

An error from SQL that csvsql or sql2csv runs has SQLAlchemy 2.1.10's type and text: `(sqlite3.OperationalError) table t already exists`, then `[SQL: ...]`, `[parameters: ...]` and `(Background on this error at: https://sqlalche.me/e/...)` on lines of their own, under the name csvkit's handler prints first (`OperationalError`, `IntegrityError`, `StatementError`, ...).

## Context

Found by BL-330. `AgateSqlTableLoader.Load` lets `SqlException` and `PythonException` out bare, so BL-332 cannot know which statement and rows failed. SQLAlchemy wraps every driver error, and any conversion error raised while an execution's parameters are processed (`StatementError: (builtins.OverflowError) date value out of range`); CompileError and the ZeroDivisionError of `--chunk-size 0` stay bare. Source, MIT (BL-336), at tag `rel_2_1_10`: `sqlalchemy/exc.py` (`StatementError._sql_message`, `DBAPIError.instance`, each class's `code`, `_version_token`), `sql/util.py` (`_repr_params`, which shortens long parameter lists) and `engine/base.py` (`_handle_dbapi_exception`). The statement text is the one SQLAlchemy writes, with `?` parameters. The driver's class comes from BL-448. Put the text in `Snip.Csvkit.Sql`'s `Errors` folder, where csvsql, sql2csv and Agatesql can all reach it; `PythonException` lives in Snip.Csvkit.Agate, which that library does not reference.

## Acceptance criteria

- [x] Unit tests pin the whole text for a statement with no parameters, one parameter set, several sets and more than ten sets, and with a value long enough to be shortened, each citing the SQLAlchemy line.
- [x] Unit tests pin the text and type name `AgateSqlTableLoader.Load` gives for an existing table, a UNIQUE failure in a batch and a TimeDelta out of range.
- [x] Each library changed and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BL-332 and BL-333 print these errors.

Touches widened to Agatesql's `CLAUDE.md`, which said its SQL errors leave bare; to `PythonStringRepr`, which now shows cell values and so must escape every unprintable character as Python does; and to Agate's project file, whose `PythonFloat.Repr` Agatesql now uses.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 54f1461d abd2f49b 47968052.
- 2026-12-22: Doing -> Done. SqlStatementException words driver and conversion errors as SQLAlchemy 2.1.10 does, and AgateSqlTableLoader.Load throws it.
