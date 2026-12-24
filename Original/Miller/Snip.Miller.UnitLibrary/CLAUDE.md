# Snip.Miller.UnitLibrary

`snip data`: the Miller port's command (https://github.com/johnkerl/miller). Wiring only: it composes the Miller part libraries beside it and returns Miller's own exit codes. Packed as `Snippy.Miller`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

Miller is under the BSD 2-Clause licence (SPDX `BSD-2-Clause`), confirmed from `LICENSE.txt` at tag v6.24.0 (ADR-0003); the repository has no `LICENSE` or `NOTICE` file at that tag, and GitHub's detection asserts none. Miller's source may therefore be read and translated; evidence in `Documentation/Product/Upstreams/Miller.md`.

Whatever ships code derived from Miller, source or binary, must carry this notice, followed by the licence's two conditions and its disclaimer as `LICENSE.txt` words them:

> BSD 2-Clause License
>
> Copyright (c) 2015- John Kerl
>
> All rights reserved.

## Scope

`snip data` takes `mlr`'s own command line: main flags, then a verb chain joined by `then`, then file names (standard input when there are none). Exit 0 on success and 1 on every error Miller reports, each one `mlr: ...` line on stderr (`Documentation/Product/Upstreams/Miller.md`, Exit codes). Every verb is ported. A format, main flag or help topic not yet ported answers `snip data: X is not yet ported from Miller.`, exit 2 (ADR-0168). The main flags are listed in `MillerUnportedOptions`: remove one there when its port lands. A help topic is not yet ported until `MillerHelpTopics` answers it; the texts come from `Snip.Miller.Help` (ADR-0269).

## Wiring (BL-176)

- `MillerRun` follows mlr's two passes. Pass one is `MillerCommandLineParser` with the scan closure: each `IMillerVerb.Scan` measures its arguments, and help and flag errors stop the run there. Pass two (`Build`) makes the transformers in chain order, which is when DSL parse errors and `put -v` output appear. Then the reader is checked first and the writer second, as mlr checks them.
- `VerbWiring/` holds an adapter each for Basic, Reshape, Stats, Join and the DSL, `nothing`, `OutputVerbAdapter` for `tee` and `split`, and `FamilyVerbAdapter` for every library written against `Snip.Miller.Verbs.Contracts` (ADR-0233). Such a library lists its verbs in its own catalogue, which `MillerVerbCatalogue` reads: porting one changes nothing here, and `snip --ai-help` lists it by itself.
- A test takes a verb out of `FakeMillerSystem.PortedVerbs`, or adds one, rather than name one that is not ported yet.
- A verb that ignores input (`seqgen`) runs through `BatchedSourceTransformer` when it is first. `MillerChain` gives a record the context its verb emits it with (ADR-0240).
- `put` and `filter` share one `DslVerbEnvironment` per chain (`MillerDslSeams`), so function literals are numbered across `then`.
- mlr has one type inference for the whole program, so `-S`, `-A` and `-O` also count among the flags of `join`, `tee`, `split`, `put` and `filter` (except `put -S`), for the verbs before them too; the last flag wins, `.mlrrc` first, then the main flags, then the verbs in order. `MillerRun` keeps the inference in force in the main options' `TypeInference` as it builds the verbs. Everything that infers a type from text takes `MillerTypeInferrer.For(options)`, never `MillerValue.InferFromText`: the readers, `VerbSurroundings.InferType` and `MillerFunctionContext.InferType`. DSL number literals, `fmtnum` results and YAML input do not follow the flags, as in mlr.
- `MillerRecordStream` holds output one `--records-per-batch` batch at a time in `MillerOutput.Held`.
  - `--igen` opens no input and ignores `-n`. It stops after a full batch once `head` wants no more, unless a `tee` or `split` before the `head` still needs the records; file inputs are read to their end.
  - An input that fails to open or read stops only that input. The last such error is printed after the stream ends.
  - `MillerInputOpener` opens every input, the main ones and join's left file: `file://` names, decompression by flag or by the end of the
    name (`MillerInputDecompression`), and what snip refuses (network and zstd input). A new way to read an input goes there, not in a reader.
    It decompresses as records are read. Damaged data throws an `IOException` with Go's message after the text before it: line formats and
    CSV end there, JSON and YAML report it, and for XTAB the opener writes it to standard error.
    `--prepipe` and `--prepipex` replace all of that: `MillerPrepipe` builds the command, asks `SideEffectGate` and stops what still runs at the end (ADR-0321).
  - A DSL error with `WritesEarlierOutput` ends the writer and keeps the output.
  - Assertions, verb runtime errors and `MillerStopException` (a family verb's `VerbStoppedException`) lose the output.
  - A failure of join's left file ends the verbs after it and the writer, and keeps the output, as one of `tee` does.
  - A passed comment goes to the held output in its place among the records, through `MillerPassedCommentOutput`. For JSON it comes before the
    records of its batch, so with `--pass-comments` a JSON batch is read whole before it is sent (ADR-0323).
  - A failure of `tee` or `split` (`MillerStopException.EndsLaterVerbs`) ends the verbs after it and the writer, and keeps the output (ADR-0255).
  - A failure after a `tee` or `split` is held back by `MillerChain` until their files have the rest of the batch (ADR-0255).
  - A writer error keeps the output.
  - `WriteStandardOutputAheadOfRecords` (redirects to stdout) writes at once.
- The real seams come from `MillerSystem.ForOneRun`:
  - `MillerDiskFiles` gives Go's error texts for each platform.
  - `MillerProcesses` runs commands through mlr's shell: `/bin/sh -c`; on Windows, `sh -c` inside MSYS2, else `%COMSPEC% /c`.
  - `MillerRunEnvironment` is the run's own copy of the environment variables: `ENV` and `--tz` change it, child processes get it, and the process's own variables are never changed (ADR-0282). `MillerProgramSearch` finds `exec`'s program in the run's `PATH`.
  - `MillerSystemTimeZones` completes the set.
  - `StartReading` starts a prepipe command: with the file itself as standard input, through `WindowsCommandStart` or `UnixCommandStart`.
  - Only these, `MillerProcesses` and `StartedCommandOutput` are excluded from coverage. Tests use `FakeMillerSystem`.
- `MillerRun` sets the command's `MillerFloatOutputFormat` (`--ofmt`) before it builds a verb (ADR-0341).
- `--tz` sets `TZ` in the run's environment, as mlr does. `MillerTimeZoneVariable` stops the run when `TZ` names no zone, at the start and when a program assigns `ENV["TZ"]`. On Windows `MillerSystemTimeZones` finds only `UTC`, as mlr.exe does (ADR-0267).

## Side effects

`--no-shell`, wherever a main flag is taken (a verb's own flags and `.mlrrc` included), or `MLR_NO_SHELL` as it was at the start,
makes `MillerRun` put `CommandRefusingProcesses` in place of `MillerSystem.Processes` before any verb is built. So everything that
starts a program must go through `MillerSystem.Processes`. A verb whose `Scan` takes main flags reports the flag in
`MillerVerbAnswer.DisablesCommands`.

Everything that writes a file or starts a program asks `SideEffectGate` (`Snip.SideEffects`) first, because the MCP server refuses
both (ADR-0213). `tee` and `split` write only through `MillerVerbOutputs`, over `MillerDiskFiles` and `MillerProcesses`.

## Output to a terminal

`MillerSystem.IsTerminal` says whether a run's standard output is the process's own terminal; never for the .NET API and the MCP
server. Then the writer at the end of the chain shows control characters in names and values as text (`^[`), unless
`--pass-terminal-escapes` was given. As in mlr, `print`, `dump`, redirects to stdout and stderr, NIDX, passed comments and
characters from U+0080 are not changed. The output of `-I` is a file, so it is not changed either.

## Rewriting files (`-I`, ADR-0329)

`MillerInPlaceRun` makes a `MillerRun` per file, and only one with `HasStreamedEverything` replaces the original. So a run that fails must
never answer 0, and no failed read may pass for the end of the input (`MillerInputOpener.StopsAtLostInput`).
