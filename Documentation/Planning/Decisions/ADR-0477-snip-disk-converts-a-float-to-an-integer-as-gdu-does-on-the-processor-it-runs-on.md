# ADR-0477: snip disk converts a float to an integer as gdu does on the processor it runs on

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation

## Context

gdu 6.0.0 converts a float64 to an integer in two places a user can reach: the numbers of an export read with `-f`, and a
float given for an integer setting in the config file. Go leaves the result for a float out of the integer's range to the
processor. The pinned binary was run on x64 and on arm64 (Linux, emulated); macOS arm64 showed the same total in CI.

| Float | x64 | arm64 |
|---|---|---|
| export number of 2^63 or more, as int64 | smallest int64 | largest int64 |
| export number below -2^63, as int64 | smallest int64 | smallest int64 |
| `ino` or `dev` of 2^64 or more, as uint64 | 2^63 | largest uint64 |
| config value 2^63, for an int setting | smallest int64 | largest int64 |

NaN and infinity cannot be written in JSON, a number past a float64 is not read on either, and the config file refuses
`.nan` and takes `-.inf` as the smallest int64 on both.

## Decision

`snip disk` picks the conversion by the processor of the running process: the arm64 column on arm64, the x64 column
on every other.

## Consequences

The same export gives different totals on the two processors, as it does with gdu. Tests of the conversions name the
processor, so that both columns run on every computer.
