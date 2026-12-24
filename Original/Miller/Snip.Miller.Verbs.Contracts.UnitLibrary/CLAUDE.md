# Snip.Miller.Verbs.Contracts.UnitLibrary

What a Miller verb family (`Snip.Miller.Verbs.Records`, `.Fields`, `.Values` and so on, ADR-0233) is written against.
Part of the Miller port behind `snip data`. References `Snip.Miller.Records` and nothing else.

A verb is a `VerbEntry` in its family's catalogue: name, measured `--help` text, and a parser.

1. The parser makes a `VerbArgumentCursor`, runs `VerbFlagLoop.Run` with a table of `VerbFlagHandler`s, checks what mlr
   checks in its first pass, and gives `VerbParseResult.Parsed(cursor.Index, construct)`. It runs twice, so it only reads.
   A verb whose flag names a file (`template -t`) has a parser with a third argument, which opens it: mlr reads such a file in
   both passes (ADR-0368).
2. `construct` gets a `VerbSurroundings` and makes the `IRecordTransformer`. What mlr checks only in its second pass goes
   here. `VerbSurroundings` is the only way to a DSL built-in, the random numbers, standard error, `--flatsep`
   and type inference. Do not write a DSL function again in a verb.
3. A run that mlr stops from inside a verb is a `VerbStoppedException` with mlr's exact standard error text, exit 1
   (`ExitCode = 2` where mlr panics). While records flow it loses the output in flight.

Records mlr emits with a context other than the current one (`tac`, `group-by`, `shuffle` hand each record on with its own
`NR` and `FILENAME`) go to `IRecordSink.Emit(record, context)` (ADR-0240).

`Snip.Miller.Verbs.Contracts.UnitTests/VerbTestRun.cs` runs one entry over records with the real DSL functions. Each
family's test project links that file.

What a verb tells the run about its input is a property of its `VerbEntry`: `IgnoresInput` (`seqgen`) and `SkipsTrivialInputLines`
(`skip-trivial-records`, which makes the CSV and TSV readers pass over a line of empty fields that is not as long as the header).

A change here reaches every family: make it its own task.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
