# ADR-0267: snip data finds time zones by name where mlr does, and stops on a TZ that names none

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-424)

## Context

mlr 6.24.0 finds a zone by name with Go's `time.LoadLocation`: the database `ZONEINFO` names, then the system's
(`/usr/share/zoneinfo`), then a Go installation's `lib/time/zoneinfo.zip`. Windows has no such system database. Measured on
2026-12-23 with the pinned releases for Windows and Linux:

| Case | mlr on Windows | mlr on Windows with `ZONEINFO` (folder or zip) or `GOROOT` | mlr on Linux |
|---|---|---|---|
| `strftime_local(0, "%Y-%m-%d %H", "Asia/Tokyo")` | `(error)` | `1970-01-01 09` | `1970-01-01 09` |
| `--tz Asia/Tokyo` or `TZ=Asia/Tokyo`, any verb | exit 1, `mlr: TZ environment variable appears malformed: "Asia/Tokyo"` | runs | runs |
| `--tz No/Such_Zone`, any verb | the same error | the same error | the same error |
| `Tokyo Standard Time` | `(error)` | `(error)` | `(error)` |
| `asia/tokyo`, `utc` | `(error)` | found | `(error)` |
| `UTC`, an empty name, `Local` | found | found | found |

- mlr checks `TZ` after it has read the command line and before anything else, and again when a program assigns `ENV["TZ"]`.
  A bad flag, `--version` and `--help` come first. The output before an assignment is kept.
- snip did not check `TZ`. On Windows its answer depended on the host: `snip` and `snip-mcp` run without ICU, so .NET found
  only Windows names (`Tokyo Standard Time`); an application using the API found IANA names too.

## Decision

- **On Windows a name finds no zone, as with mlr.exe**, in every host. Only `UTC`, an empty name and `Local` work.
- **On Linux and macOS the system's database is used through `TimeZoneInfo`**, as in ADR-0110, without the Windows names .NET adds.
  On Linux the spelling must be exact. On macOS any letter case is taken, because its file system usually ignores case; that was not
  measured.
- **A `TZ` that names no zone stops the run with mlr's message and exit 1** on every platform, at the start and at an assignment.
- `Local` as the value of `TZ` is the computer's own zone, as in Go.

Rejected: answering `Asia/Tokyo` on Windows from Windows' own zones. It would help a person who types it, but
.NET maps the names only with ICU, which `snip` leaves out, and Windows keeps few of the older rules, so times in the past could be wrong
with nothing to show it. An error is plain, and it is what a script written for mlr.exe already meets.

## Consequences

- A person on Windows who needs zone names can give mlr a database through `ZONEINFO`. snip does not read `ZONEINFO` or `GOROOT` yet,
  on any platform: `TimeZoneInfo` cannot load those files. BL-690 adds that, and with it the way to use `Asia/Tokyo` on Windows.
- An environment with `TZ=Asia/Tokyo` set for other programs stops every `snip data` run on Windows, as it stops mlr.exe.
  `--tz UTC` or an unset `TZ` avoids it.
- Two smaller differences remain, also in BL-690: an empty `TZ` on Windows is the computer's own zone in mlr and UTC in snip; and a bad
  assignment to `ENV["TZ"]` inside a DSL function makes that function return an error in mlr, where snip stops.
