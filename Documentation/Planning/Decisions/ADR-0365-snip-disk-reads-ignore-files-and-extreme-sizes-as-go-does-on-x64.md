# ADR-0365 — snip disk reads ignore files and extreme sizes as Go does on x64

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-671)

## Context

An `-X` line longer than a Windows path, and an export whose sizes add up to more than an int64 holds, ended `snip disk` with an unhandled
exception. Measured with the pinned gdu 6.0.0 on Windows and on Linux, both x64:

- gdu reads `-X` and `-G` files with Go's `bufio.Scanner`. A line of 65,535 bytes is read and one of 65,536 is `Error: bufio.Scanner: token
  too long`, a carriage return counted, a line feed not. Comments and blank lines count too. `-X` compiles each pattern before it reads
  on, so a bad pattern in an earlier line is the error given; a bad one after the long line is not reached.
- Only a line feed ends a line, and a byte order mark belongs to the first pattern. A directory is `read DIR: is a directory`, on Windows
  `read DIR: Incorrect function.`
- A pattern whose absolute form Windows refuses, over 32,766 characters or of only spaces, is used without that form.
- Sums of sizes and item counts wrap around. A whole below nothing gives a negative percentage and an empty bar that is wider the smaller
  the percentage: 9e18 twice is -396.8 PiB, -2014.6% and 211 spaces.
- A size in an export that no int64 holds, 9223372036854775807 included as it is read as a float64, becomes -9223372036854775808.

The last is what an x64 processor gives. Go leaves such a conversion to the processor, and ARM gives the nearest int64.

## Decision

- **Ignore files are read line by line with Go's limit**, so a file without an end is refused at 64 KiB and is never held whole.
- **Every sum over the items of a tree or the disks wraps around**, through `WrappingSum` in the terminal UI.
- **A float out of range becomes the smallest int64 on every platform**, as on x64: the same export gives the same listing everywhere.
- **Bars stay bounded** at 10,000 columns each way, where gdu writes as many as the percentage says, and runs out of memory when the whole is
  exactly 0.

## Consequences

- On an ARM Mac snip shows such a size as x64 gdu does, not as the gdu for that Mac would. That gdu is not measured.
- A pattern that is not UTF-8 is still accepted where gdu refuses it (BL-854).
