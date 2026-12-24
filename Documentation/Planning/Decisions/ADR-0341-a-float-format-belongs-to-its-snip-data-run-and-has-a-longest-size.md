# ADR-0341 — A float format belongs to its snip data run, and has a longest size

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-704)

## Context

mlr 6.24.0 keeps the format of `--ofmt` and `MLR_OFMT` in a global variable, which `Mlrval.String()` reads whenever a float becomes
text. snip's counterpart is `MillerValue.OutputText`, read in some sixty files. In the .NET API and the MCP server many runs share one process.

Measured with mlr on Windows:

- The format is set after the flags and `TZ` are read, before a verb is built or `help` and `version` answer. A fault is printed twice.
- With `-I`, each file reads `MLR_OFMT` anew. A program can change it through `ENV`; an empty one leaves the last format in force.
- Lengths and distinct values (`minlen`, `maxlen`, `distinct_count`, the DSL's `mode` and `antimode`) use the text a float was read
  from. A format without a number's verb (`%s`) gives the shortest digits. YAML output ignores the format.
- Go reads a width or precision up to 10,000,009; above that the directive has no verb and the text is short:
  `%.2000000000f` gives `%!(NOVERB)%!(EXTRA float64=0.1234567)`. With `%.9999999f` one float of three characters becomes 10 MB.

## Decision

- **`MillerFloatOutputFormat`** holds the format in an `AsyncLocal`, as `SideEffectGate` does (ADR-0213). `MillerCommand.Run` starts one,
  empty, for each command and ends it in a `using`, so also after an exception. It reaches the threads the run starts, such as the fresh
  stacks of ADR-0254, and no other run. A run started inside another run has its own.
- **One command has one format, which its `-I` runs share and replace.** That gives mlr's answer for a program that changes `MLR_OFMT`.
- **Not a parameter:** passing the format to every place that asks for a text would change sixty files, and a place that forgot it would
  silently print the wrong text. Not a field of each value either: that costs memory in every run, and values are made without a run at hand.
- **`MillerValue.OriginalText`** is Go's `OriginalString()`. Formatted texts are never kept in the value, so a value used by two runs is safe.
- **`Snip.Miller.Records` takes the format as a delegate**, since the formatter lives in `Snip.Miller.Dsl.Functions`, which it may not reference.
- **A format, its width and its precision are at most 1,100.** More is an error before anything is read, exit 1. A double needs at most 1,074
  digits after the point, so every float can still be written exactly. What Go does not read at all still answers as mlr does.

## Consequences

- `snip data` refuses `--ofmt %.5000f`, which mlr formats.
- The limit bounds what one float becomes, not what a run writes. The MCP server collects a run's whole output in memory: 20,000 floats
  written with 4,096 digits (82 MB) took it to 1.7 GB, which is why the limit is close to what a double can need. `seqgen` and `fmtnum`
  can still ask for any amount there, so the server needs a limit of its own (BL-810).
