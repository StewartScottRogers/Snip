# ADR-0157: csvsql's CREATE TABLE dialects register themselves as parts of one partial registry

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-327)

## Context

ADR-0153 decision 4 puts csvsql's `CREATE TABLE` text for every `--dialect` in
`Snip.Csvkit.Agatesql.UnitLibrary`, one self-registering file per dialect, so that BL-328 (postgresql,
mysql) and BL-329 (mssql, oracle, the rest) add files without touching BL-327's. Snip publishes native AOT,
so a registry may not scan assemblies by reflection, and a `[ModuleInitializer]` in a library is flagged by
CA2255 (warnings are errors). agate-sql compiles with SQLAlchemy's `StrCompileDialect` when csvsql gets no
`--dialect` (`agatesql/table.py` lines 332-337), which is csvsql's most common output.

## Decision

1. **`SqlDialectRegistry` is a `static partial class`.** Each dialect is a folder `Dialects/<Name>/` holding
   `SqlDialectRegistry.<Name>.cs`, a part whose public static property is initialised by
   `Register(new SqlDialect(...))`. The registry's own file names no dialect and reads its dictionary through
   a static field, so the first lookup runs the type initializer and with it every part's property; the
   dictionary itself lives in a nested class so it exists whatever order the parts' initializers run in. No
   reflection, no module initializer, no central list.
2. **A dialect is composed, not subclassed:** a name, an identifier preparer, a type compiler and a DDL
   compiler, each a port of the SQLAlchemy class with virtual members. A dialect whose SQLAlchemy compiler
   overrides a method subclasses only that compiler.
3. **The default dialect is BL-327's** (`Dialects/Default/`), because `to_sql_create_statement` uses it with no
   `--dialect`; it is not registered by name, as `default` is not one of csvsql's choices.
4. **agate-sql's own logic, keyed on dialect names** (`make_sql_table`'s lengths for `ingres`/`mysql`,
   precision and scale for `ingres`/`mssql`/`mysql`/`oracle`, the `BIT`, `DATETIME`, `FLOAT` and `INTERVAL`
   maps), is translated whole in `Tables/AgateSqlTable.cs`, so the later dialect tasks only compile the types
   it already chooses.

## Consequences

- BL-328 and BL-329 each add folders under `Dialects/` and their tests, and edit no BL-327 file.
- A unit test reflects over the registry's public `SqlDialect` properties and checks each is found by name, so
  a dialect file that forgets `Register` fails the build's tests.
