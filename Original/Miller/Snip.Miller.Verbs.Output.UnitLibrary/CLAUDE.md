# Snip.Miller.Verbs.Output.UnitLibrary

`tee` and `split`: the two verbs that write files or start a command. Part of the Miller port behind `snip data`.

- References `Snip.Miller.Records` and `Snip.Miller.Verbs.Contracts` (ADR-0233). Unlike the other families' verbs, these take any
  main flag among their own (`tee --ojson x`), so they have their own `OutputVerbEntry` and, in `Snip.Miller`,
  `OutputVerbAdapter`.
- **Nothing here touches the disk or a process.** Every file, folder and command goes through `IVerbOutputs`, which
  `MillerVerbOutputs` implements over `MillerDiskFiles` and `MillerProcesses`; those ask `SideEffectGate` (ADR-0213). Keep it so.
- Record data may choose a file's name only through `SplitFileNames`, which escapes it unless `-e` is given. It never
  reaches `IVerbOutputs.StartCommand`.
- `IVerbMainFlags.Read` and each `Parse` run twice and write nothing; what opens a file or makes a folder is in the
  construct step.
- What mlr does by chance when a file does not take every record, and what Snip does: ADR-0255.
- Miller is BSD 2-Clause (ADR-0003): `pkg/transformers/{tee,split}.go` and `pkg/output/file_output_handlers.go` at v6.24.0 may be
  read and translated. Every expected output in the tests is measured on the pinned mlr 6.24.0.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
