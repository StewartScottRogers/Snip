# Snip.Miller.Verbs.Basic.UnitLibrary

Basic verbs: cat, head, tail, cut, having-fields, label, rename, reorder, sort, uniq. Part of the
Miller port behind `snip data`, translated from mlr 6.24.0's `pkg/transformers` (BSD-2-Clause;
attribution in `Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md`).

- References `Snip.Miller.Records` and no other Miller part (ADR-0075).
- `BasicVerbs.All` lists each verb as a `BasicVerb`: its name, its `--help` text and its
  `BasicVerbParser`. The parser takes the whole command line after the program name, with
  bundled short flags already split (Miller's `Getoptify`, done by `Snip.Miller.Options`), and the
  verb's index; it answers a `VerbParse`: the `IRecordTransformer` and the index after the verb's
  arguments, help (print `Usage` on stdout, exit 0), or failure (write `ErrorText` on stderr,
  exit `ExitCode`).
- One file per verb (`<Verb>Verb.cs`, the flags) and its transformer (`<Verb>Transformer.cs`).
  Flags are walked by `VerbArguments`, which ports `pkg/cli/verb_utils.go` and stops with a
  `VerbParseStop` for help or an error.
- Every message, help text and output record is measured from the pinned mlr 6.24.0; the tests
  name the measured answer (`MeasuredHelp` holds the captured `--help` texts).
- ADR-0124: a Go panic in flag parsing gives its first line and exit 2; regexes are Go's
  (ADR-0263), with its replacement rules; `sort` sorts twelve or fewer groups with Go's insertion
  sort and more stably.
- `NaturalOrder` translates github.com/facette/natsort's `Compare` (BSD-3-Clause, Copyright (c)
  2015 Vincent Batoufflet and Marc Falzon; licence confirmed at commit 2cd4dd1e2dcb, the version
  mlr 6.24.0's `go.mod` pins). The notice stays with it.
- `count-distinct` shares `uniq.go` upstream but belongs to `Snip.Miller.Verbs.Stats`.
- A verb that holds a record emits it with the context it was read with (ADR-0240).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
