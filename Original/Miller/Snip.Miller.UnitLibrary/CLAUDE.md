# Snip.Miller.UnitLibrary

`snip data`: the Miller port's command. Wiring only. Package `Snippy.Miller`.

At most 8,192.

## Licence and attribution

Miller is `BSD-2-Clause` (ADR-0003, `Documentation/Product/Upstreams/Miller.md`): its source may be read and translated.

Whatever ships code derived from Miller, source or binary, must carry this notice, followed by the licence's two conditions and its disclaimer as `LICENSE.txt` words them:

> BSD 2-Clause License
>
> Copyright (c) 2015- John Kerl
>
> All rights reserved.

## Scope

`snip data` takes `mlr`'s command line: main flags, verbs joined by `then`, file names. Exit 0, or 1 on every error Miller reports (`Documentation/Product/Upstreams/Miller.md`, Exit codes). A main flag or help topic not yet ported answers `snip data: X is not yet ported from Miller.`, exit 2 (ADR-0168): `MillerUnportedOptions` lists the flags, `MillerHelpTopics` the topics. Help texts are in `Snip.Miller.Help` (ADR-0269).

## Verbs by library

`Snip.Miller.Verbs.`
`Basic`: cat head tail cut having-fields label rename reorder sort uniq. `Join`: join. `Reshape`: reshape nest unsparsify fill-down fill-empty sec2gmt. `Stats`: stats1 stats2 count count-distinct merge-fields top step. `Records`: check decimate gap grep group-by group-like repeat seqgen skip-trivial-records tac. `Fields`: altkv case regularize remove-empty-columns sort-within-records sparsify template unspace. `Summaries`: summary describe. `BootstrapCi`: bootstrap-ci. `Charts`: bar histogram sparkline. `Nesting`: flatten json-parse json-stringify unflatten. `Output`: split tee. `Sampling`: bootstrap sample shuffle. `Tallies`: count-similar fraction rank most-frequent least-frequent surv. `Values`: sub gsub ssub clean-whitespace format-values sec2gmtdate latin1-to-utf8 utf8-to-latin1.
`Snip.Miller.Dsl.Evaluator`: put filter. Here: nothing.

## Wiring (BL-176)

- `MillerRun` follows mlr's two passes. Pass one is `MillerCommandLineParser` with the scan closure: each `IMillerVerb.Scan` measures its arguments, and help and flag errors stop the run there. Pass two (`Build`) makes the transformers in chain order, which is when DSL parse errors and `put -v` output appear. Then the reader is checked, then the writer.
- `VerbWiring/` adapts each library to `IMillerVerb`; `FamilyVerbAdapter` takes every one written against `Snip.Miller.Verbs.Contracts` (ADR-0233), and `MillerVerbCatalogue` reads its list.
- On Windows the executable expands arguments as mlr.exe does (ADR-0399).
- A verb that ignores input (`seqgen`) runs through `BatchedSourceTransformer`, which can stop it (ADR-0511). `MillerChain` passes on the context a verb emits a record with (ADR-0240).
- `skip-trivial-records` sets `Reader.SkipTrivialRecords` as it is built. `join` copies the value then.
- `put` and `filter` share one `DslVerbEnvironment` per chain, numbering function literals across `then`.
- mlr has one type inference for the whole program, so `-S`, `-A` and `-O` also count among the flags of `join`, `tee`, `split`, `put` and `filter` (except `put -S`), for earlier verbs too; the last wins (`.mlrrc`, main flags, verbs). `MillerRun` keeps it in the options' `TypeInference` as it builds the verbs. Infer from text only through `MillerTypeInferrer.For(options)`, never `MillerValue.InferFromText` (also `VerbSurroundings.InferType`, `MillerFunctionContext.InferType`). DSL literals, `fmtnum` results and YAML input ignore the flags, as in mlr.
- `MillerRecordStream` holds output one `--records-per-batch` batch at a time in `MillerHeldText` (ADR-0446).
  - `--igen` opens no input and ignores `-n`. Once `head` wants no more it stops after the batch; other inputs 10,000 records on, or not at all
    (`MillerEarlyStop`, ADR-0345).
  - An input that fails to open or read stops only that input; a row of the wrong length, its batch (ADR-0455). The last error prints at the end.
  - `MillerInputOpener` opens every input, the main ones and join's left file: `file://` names, decompression by flag or by the end of the
    name (`MillerInputDecompression`), and what snip refuses (network and zstd input). New ways to read input go there.
    Decompression streams. Damaged data throws an `IOException` with Go's message after the text before it: line formats and
    CSV end there, JSON and YAML report it, and for XTAB the opener writes it to standard error.
    `--prepipe` and `--prepipex` replace all of that: `MillerPrepipe` builds the command, asks `SideEffectGate` and stops what still runs (ADR-0321, ADR-0451).
  - A DSL error with `WritesEarlierOutput` ends the writer and keeps the output.
  - Assertions, verb runtime errors, `MillerAbsentTextException` and `MillerStopException` lose the output.
  - A failure of join's left file ends the verbs after it and the writer, and keeps the output, as one of `tee` does.
  - A passed comment goes to the held output in its place among the records, through `MillerPassedCommentOutput`. For JSON it comes before the
    records of its batch (ADR-0323).
  - A failure of `tee` or `split` (`MillerStopException.EndsLaterVerbs`) ends the verbs after it and the writer, and keeps the output (ADR-0255).
  - A failure after a `tee` or `split` is held back by `MillerChain` until their files have the rest of the batch (ADR-0255).
  - A writer error and `-x`'s data error (`MillerDataErrorCheck`, ADR-0374) keep it, once the batch ends (ADR-0428).
  - `WriteStandardOutputAheadOfRecords` (redirects to stdout) writes at once.
- `MillerByteStreams` keeps every byte of the standard streams (ADR-0420).
- `MillerSystem.ForOneRun` has the real seams:
  - `MillerDiskFiles` has Go's error texts per platform.
  - `MillerProcesses` runs commands through mlr's shell: `/bin/sh -c`; on Windows, `sh -c` inside MSYS2, else `%COMSPEC% /c`.
  - `MillerRunEnvironment`: the run's copy of the environment, for `ENV`, `--tz` and children (ADR-0282).
  - `StartReading` starts a prepipe command: with the file itself as standard input, through `WindowsCommandStart` or `UnixCommandStart`.
  - `Start` gives `| command` and `tee -p` a `CommandInput`: quiet while the pipe has room, however slow.
    `EndCommands` ends what was left open (ADR-0359, ADR-0461, ADR-0508).
  - Coverage excludes only what starts, holds or feeds a program. Tests use `FakeMillerSystem` (`PortedVerbs`).
- `--ofmt` is set before a verb is built (ADR-0341).
- `MillerOutputColours` decides the colours, a verb's own flags (`MillerVerbColours`); `MillerRunColours` has those of redirects, `tee`, `split` and map text (ADR-0349).
- `--tz` sets the run's `TZ`. `MillerTimeZoneVariable` stops the run when `TZ` names no zone, also when a program sets it. On Windows only `UTC` is found (ADR-0267), unless `ZONEINFO` or `GOROOT` names a database (ADR-0498).

## Cancellation (ADR-0381)

Open and read only through `MillerDiskFiles`, and wait for programs through the run's `CancellableCalls`. A verb with long work between
records looks at `sink.Cancellation`. Windows: `WindowsProcessJob` (ADR-0513).

## Side effects

`--no-shell`, also among a verb's flags or in `.mlrrc`, or `MLR_NO_SHELL` as it was at the start,
makes `MillerRun` put `CommandRefusingProcesses` in place of `MillerSystem.Processes` before any verb is built. Start programs only through `MillerSystem.Processes`. A verb whose `Scan` takes main flags reports the flag in
`MillerVerbAnswer.DisablesCommands`.

What writes a file or starts a program asks `SideEffectGate` first (ADR-0213). Off Windows a name or command that is not UTF-8 is refused (ADR-0481). `tee` and `split` write only through `MillerVerbOutputs`, over `MillerDiskFiles` and `MillerProcesses`.

## Output to a terminal

`IsTerminal` and `ErrorIsTerminal` are never true for the .NET API or MCP server. At a terminal control characters from files are text (ADR-0415; Miller.md, Control characters). A new message goes to `invocation.Error`.

## Rewriting files (`-I`, ADR-0329)

`MillerInPlaceRun` makes a `MillerRun` per file, and only one with `HasStreamedEverything` replaces the original: a failed run must
never answer 0, no failed read may pass for the end of input (`MillerInputOpener.StopsAtLostInput`).
