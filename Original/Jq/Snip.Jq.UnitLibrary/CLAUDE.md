# Snip.Jq.UnitLibrary

`snip json`: the jq port's command (https://github.com/jqlang/jq). Wiring only: it composes the Jq part libraries beside it and returns jq's own exit codes. Packed as `Snippy.Jq`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

jq-1.8.2's own code is under the MIT licence, confirmed on 2026-12-17 from `COPYING` at tag jq-1.8.2 ("jq is copyright (C) 2012 Stephen Dolan" and the MIT permission text) (ADR-0003). GitHub's detection asserts nothing (`NOASSERTION`) because `COPYING` also carries the notices of code jq bundles: David M. Gay's `dtoa.c` and `g_fmt.c`, decNumber (ICU licence), Heimdal (BSD-2-Clause) and NetBSD `strptime()` (BSD-2-Clause). jq's manual (`docs/`) is CC BY 3.0. Evidence in `Documentation/Product/Upstreams/Jq.md`.

**The port may read jq's own source** (the C files and `src/builtin.jq`) and translate it to C#. It does not translate the bundled third-party code: number formatting, decimal literals and `strptime` are built from the base class library and the measured behaviour. A part task that must read one of those bundled files adds its notice to the attribution below first.

Whatever ships code derived from jq carries this notice and the MIT permission text:

> snip json is a C# port of jq 1.8.2.
> jq is copyright (C) 2012 Stephen Dolan. Licensed under the MIT License.

## Oracle and layout

The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002); `Documentation/Product/Upstreams/Jq.md` holds the measured options, exit codes and environment. The Windows build writes CR LF unless `-b` is given; Linux and macOS write LF. The part libraries and what each may reference are ADR-0081: `Snip.Jq.Json` (values, reading, writing), `Lexer`, `Parser`, `Evaluator`, the four `Builtins.*` libraries and `Options`; this project only wires them.
