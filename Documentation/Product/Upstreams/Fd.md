# fd (`snip find`)

Upstream: <https://github.com/sharkdp/fd>, pinned at v10.5.2 in `UpstreamVersions.json`.

## Licence

fd is dual-licensed, `MIT OR Apache-2.0`, confirmed at tag v10.5.2 on 2026-12-16 from:

- `LICENSE-MIT`: "Copyright (c) 2017-present The fd developers".
- `LICENSE-APACHE`: Apache License 2.0, "Copyright 2017-2020 fd developers".
- `Cargo.toml`: `license = "MIT OR Apache-2.0"`.
- `README.md`, "License": "distributed under the terms of both the MIT License and the Apache
  License 2.0".

The repository root has no `NOTICE` file at that tag. GitHub's detection names only Apache-2.0.

Snip takes fd under the MIT licence, the same licence as Snip's own code. The attribution this
requires is in `Original/Fd/Snip.Fd.UnitLibrary/CLAUDE.md`.

## How the port is made

**The port may read fd's source** and translate it to C#. ADR-0003 asks for the licence to be
confirmed first, and it is, above; the MIT licence allows a derived work that keeps its copyright
and permission notice. The fd 10.5.2 binary, not the source, decides what the correct output and
exit codes are (ADR-0002).

## Options of the first slice

**Not measured yet.** fd 10.5.2 was not installed when this file was written, so it states no
behaviour or exit code. These are the options to measure:

| Option | fd 10.5.2 behaviour | Exit codes |
|---|---|---|
| pattern | not measured | not measured |
| `-e` | not measured | not measured |
| `-t` | not measured | not measured |
| `-H` | not measured | not measured |
| `-I` | not measured | not measured |
| `-d` | not measured | not measured |
| `-a` | not measured | not measured |
| `-0` | not measured | not measured |
| `-g` | not measured | not measured |
| `-x` | not measured | not measured |
