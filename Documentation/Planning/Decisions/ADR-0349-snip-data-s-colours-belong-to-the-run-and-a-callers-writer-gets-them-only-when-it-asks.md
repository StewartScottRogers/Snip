# ADR-0349 — snip data's colours belong to the run, and a caller's writer gets them only when it asks

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-705)

## Context

mlr 6.24.0 keeps when to colour, and the colours, in global variables (`pkg/colorizer`). Measured on Windows, and at a pseudo-terminal on Linux:

- The colour flags among a verb's own arguments (`put -C`, `join -M`, `tee --key-color red`) change the globals too, so they count for every
  verb, for `print` and `dump` in any of them, and for the records. The last flag wins, and the verbs' come after all main flags.
- At a terminal only the records that end the chain, and help, are coloured. Redirects (also `> stdout`), `tee`, `split`, `print`, `dump`
  and `-I` stay plain. With `-C` or `MLR_ALWAYS_COLOR` all of these are coloured.
- With `-C` a map or an array is coloured whenever it becomes text, also when that text is data: `string($m)`, `json_stringify`,
  `json-stringify`, `nest --evar`, grouping keys and `maxlen`. After `json-stringify`, `json-parse` then gives `(error)` for a map.
- The variables are read once, as mlr starts. A program that sets them through `ENV` changes no colour, not even for a later file of `-I`.
- Control characters in the data are replaced before the colours go around the text, and only where BL-709 found it.

## Decision

- **`MillerOutputColours`** reads the variables once for a command, and with the options decides the colours. `MillerVerbColours` carries a
  verb's flags to the run, which applies them before it builds a verb: the state mlr has once every verb is read.
- **The colours of the records are given to the writer** through `FieldTextStyle` (BL-709), which puts them around a text that is finished.
- **`MillerRunColours`** holds what is coloured away from the terminal, in an `AsyncLocal` as `MillerFloatOutputFormat` does (ADR-0341), since
  the JSON text of maps and arrays is made in three libraries and read in dozens of verbs and functions. `MillerCommand.Run` starts one,
  empty, for each command and ends it in a `using`, so also after an exception.
- **mlr's coloured data is copied**, although it is of little use, because `-C` is asked for and a script cannot tell the difference then.
- **`MLR_ALWAYS_COLOR` is read only when the output is the process's own.** A caller of the .NET API or the MCP server gives a writer of its own
  and reads the result; a variable in the server's environment must not put escapes in it. `-C` in the call still colours. A `.mlrrc`
  the server's user wrote is read there as every option in it is, colours included.
- **A colour from the user is looked up, never copied.** `MillerColorNames.Escapes` makes the escapes from its table and from a number.

## Consequences

- The colours in the options are only right once the verbs' flags are applied, so nothing may read them while the command line is parsed.
- Code that writes a map or an array as text without `MillerValueString`, `JsonText` or `json_stringify` has to add the colours itself.
- `--pass-color` and `--fail-color` are accepted and change nothing: only mlr's `regtest`, which is not ported, uses them.
