---
id: BL-331
title: Create Snip.Csvkit.Csvsql: arguments, checks and CREATE TABLE output
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-327, BL-286]
touches: [Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests, Snip.slnx, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Parsing/ArgumentAction.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Parsing/Argument.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Parsing/ParserAction.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Parsing/ParseRun.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Parsing/AppendActionTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-331 — Create Snip.Csvkit.Csvsql: arguments, checks and CREATE TABLE output

## Goal

Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary parses csvsql's arguments with csvkit's argparse behaviour and, with no --db and no --query, prints CREATE TABLE per input file in the chosen --dialect.

## Context

Source: csvkit 2.2.0 csvsql.py (add_arguments, main's option checks, _failsafe_main's no-connection branch) and cli.py. Add the projects with .claude/skills/new-project/SKILL.md, register them in Snip.slnx, and give each its own CLAUDE.md (at most 8,192 characters). Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, as CsvsortTool.Run does, so the wiring task registers it with one line. Execution (--query, --db, --insert) is BL-332 for this project's Execution/ folder and is stubbed here as the connection-present branch calling an IConnectionRunner interface. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests pin every csvsql option in Documentation/Product/Upstreams/Csvkit.md parsing (including unique-prefix abbreviations and mixed option order).
- [x] Unit tests pin each argparser.error text in csvsql.py (exit 2, usage first), including `You must provide an input file or piped data.`, the --dialect, --insert, --no-create, --create-if-not-exists, --overwrite, --before-insert, --after-insert and --chunk-size dependency checks and the mutual exclusion of --no-create and --create-if-not-exists.
- [x] Unit tests pin CREATE TABLE output for one and several files, --tables, stdin as `stdin`, -I, and -V printing `csvsql 2.2.0`.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.IO, System.Text; csvkit's shared pieces come from Snip.Csvkit.Arguments and Snip.Csvkit.Agate.

Widened touches (2026-12-18): csvsql's `--query`, `--prefix` and `--engine-option` use argparse's `append` action, which Snip.Csvkit.Arguments lacked; it is added there (CPython 3.14.11 `_AppendAction`, `_copy_items`) with `AppendActionTests`. No task in Doing touched those files.

Plan: `CsvsqlArguments` (parser, `FindArgumentError`), `CsvsqlOptions` (what `main` reads after lines 115-117), `CsvsqlInputs` (lazy opens, one shared standard input), `CsvsqlTableReader` (`from_csv`), `CsvsqlTool` (order of `run`/`main`, statements via Agatesql), `IConnectionRunner` + `CsvsqlConnectionRun` for BL-332, with `Execution/NotYetPortedConnectionRunner` as the default until then (exit 2, a message on stderr).

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 1be87cad 6a454cfc 906ecda7 f8e0fa2e.
- 2026-12-18: Delivered: Snip.Csvkit.Csvsql (104 unit tests) and argparse's append action in Snip.Csvkit.Arguments (6 tests); both at 100% line and branch, worst CRAP 8 and 10; solution build clean; every csvkit test project green.
- 2026-12-18: Doing -> Done. snip csv csvsql's library parses every option, makes main's checks and prints CREATE TABLE per file (--tables, stdin, -I, --dialect sqlite); the connection branch is BL-332's IConnectionRunner
