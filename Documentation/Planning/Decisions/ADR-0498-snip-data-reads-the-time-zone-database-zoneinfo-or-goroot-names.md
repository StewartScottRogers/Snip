# ADR-0498: snip data reads the time-zone database ZONEINFO or GOROOT names

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-938)

## Context

A user on Windows reported that every named time zone gives `(error)` in `snip data`. mlr.exe does the same without a database, and finds one through
`ZONEINFO` or `GOROOT` (ADR-0267). `TimeZoneInfo` cannot load a TZif file from a path.

Measured with mlr 6.24.0 on Windows with made-up and real TZif files:

- `ZONEINFO` is a folder, or a zip when its value ends in `.zip` in that case. Zip entries must be stored, and are matched in their exact spelling.
- A `ZONEINFO` that does not exist, lacks the zone, or holds a damaged or compressed file falls back to `lib/time/zoneinfo.zip` under `GOROOT`.
- A program that sets `ENV["ZONEINFO"]` before its first named zone is obeyed. One that sets `ENV["GOROOT"]` is not.

## Decision

- On every platform a name is looked for as Go looks: in `ZONEINFO`, then in the system's database, then under `GOROOT`. `ZONEINFO` is read from
  the run's environment at the first zone looked for, `GOROOT` as the run started with it.
- `snip data` evaluates these files itself: the listed changes, then the closing POSIX `TZ` string, and Go's choice of type before the first change.
- While the user's settings are ignored (an MCP call, ADR-0440) neither variable is obeyed, also when the program sets it.
- The files are untrusted. A name that starts with a separator, holds `..`, `:` or a NUL, or on Windows names a device is refused.
  A database, or a link to one of its files, whose path starts with two separators (a network path, a Windows device or pipe) is not opened.
  Only a file with a length is opened, so no pipe or device. A zone file, zip directory or zip entry is at most 10 MiB, Go's limit for a zone
  file; a zip at most 64 MiB; an offset at most a week. Every count in a file is checked against its length.

## Consequences

`strftime_local(0, "%Y-%m-%d %H %Z", "Asia/Tokyo")` gives `1970-01-01 09 JST` on Windows with either variable set, and `--tz` and `TZ` take such names.
Without them nothing changes. snip differs from mlr in refusing the names and paths above, where mlr may open them: a database on a network share is
not read. A folder below the database that is itself a link is followed.
