# SNIP-RECIPE-0001 - Find files changed in the last 24 hours

| Field | Value |
|---|---|
| ID | SNIP-RECIPE-0001 |
| Version | snip 0.1.0 and later (`snip find`, ported from fd) |
| Capability | `snip find --changed-within` |
| State-changing | No: the command only reads the file system |

## Purpose

List the regular files under a directory whose modification time is within the last 24 hours,
for example to see what a build or an editing session touched today.

## Prerequisites

`snip` on the path, or the `Snippy.Snip.Api` package called through `SnipClient`.

## Fixture

A directory `<fixture>` holding two regular files with controlled modification times:

| File | Modification time |
|---|---|
| `recent.txt` | 1 hour before the command runs |
| `old.txt` | 48 hours before the command runs |

## Command

```command
snip find --changed-within 24h --type f . <fixture>
```

`<fixture>` is the fixture directory's path. The pattern `.` matches every name.

## Expected exit code

```exit-code
0
```

## Expected output

Standard output is one line, the fixture directory's path joined to `recent.txt` with the
platform's directory separator, followed by a line feed. `old.txt` is not listed.

```stdout
<fixture>/recent.txt
```

Standard error is empty.

## Verification

`Cookbook/Snip.Cookbook.IntegrationTests/FindChangedWithin24HoursRecipeTests.cs` builds the
fixture in a temporary directory, reads this file's command, exit code and output blocks,
runs the command through `SnipClient` and compares exit code, standard output and standard
error.

## Common failure modes and recovery

- A file copied or extracted from an archive keeps its old modification time and is not
  listed: touch it, or widen the window (`--changed-within 7d`).
- No match is still exit code 0 with empty output, as fd; check the search path if nothing
  is listed.
- Hidden files and files matched by `.gitignore` are skipped, as fd: add `--hidden` or
  `--no-ignore` to include them.

## Safety

The command reads directory entries and their times only; it changes nothing.
