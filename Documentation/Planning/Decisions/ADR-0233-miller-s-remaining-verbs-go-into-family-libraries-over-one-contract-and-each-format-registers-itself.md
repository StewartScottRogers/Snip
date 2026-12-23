# ADR-0233: Miller's remaining verbs go into family libraries over one contract, and each format registers itself

- Status: Accepted
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-422)

## Context

`mlr -l` of the pinned 6.24.0 lists 74 verbs. `snip data` has 27; 47 answer "not yet ported" (ADR-0168). Of the formats,
box works since BL-519 and ASV matches mlr. YAML, DCF, recutils, gen and DKVPX (`dkvpx`) are not ported. USV is
accepted but wrong: its separators are written as three characters each, and are not found in input.

Three things stand in the way of porting these side by side:

- Every port would edit the same files: `MillerVerbCatalogue`, the count and the example verb in its tests, the verb
  list in `MillerAiHelp`, the shared differential test class, and the two format catalogues.
- ADR-0075 lets a verb library see only `Snip.Miller.Records`. Basic, Reshape and Stats therefore each hold their own argument
  cursor, regex and value text. More copies would follow, and many of the 47 verbs are a DSL function applied to
  a field, or need its arithmetic.
- `summary` and `bootstrap-ci` compute the statistics of `stats1`, which are internal to `Snip.Miller.Verbs.Stats`.

## Decision

### Verbs

One library per family, each built by one task. All 47 verbs:

| Library (`Snip.Miller.` ...) | Verbs | Task |
|---|---|---|
| `Verbs.Records` | seqgen | BL-629 |
| `Verbs.Records` | tac, group-by, group-like, decimate, gap, grep, repeat, skip-trivial-records, check | BL-630 |
| `Verbs.Fields` | altkv, regularize, sort-within-records, template, sparsify, remove-empty-columns, unspace, case | BL-631 |
| `Verbs.Values` | sub, gsub, ssub, clean-whitespace, format-values, sec2gmtdate, latin1-to-utf8, utf8-to-latin1 | BL-632 |
| `Verbs.Nesting` | flatten, unflatten, json-parse, json-stringify | BL-633 |
| `Verbs.Tallies` | count-similar, fraction, rank, most-frequent, least-frequent, surv | BL-634 |
| `Verbs.Charts` | bar, histogram, sparkline | BL-635 |
| `Verbs.Summaries` | summary, describe | BL-615 |
| `Verbs.Sampling` | bootstrap, sample, shuffle | BL-616 |
| `Verbs.BootstrapCi` | bootstrap-ci | BL-617 |
| `Verbs.Output` | tee, split | BL-619 |

- **`Snip.Miller.Verbs.Contracts` holds what a verb library is written against**: `VerbEntry`, the argument cursor and flag
  loop, the two-step parse (flags first, transformer later, as mlr does), one regex class, `VerbStoppedException`, and
  `VerbSurroundings`. Through the last a verb gets a DSL built-in by name, the run's random draws, a text file, standard
  error, `--flatsep` and type inference, so a verb and the DSL function it stands for cannot differ, and the verb
  library does not reference the DSL. The four older verb libraries stay as they are.
- **References, extending ADR-0075.** A family references `Records` and `Verbs.Contracts`. Two exceptions: `Verbs.Nesting`
  references `Formats` (flattening and JSON), and `Verbs.Summaries` and `Verbs.BootstrapCi` reference `Verbs.Stats` for one
  public class, `Stats1Statistic` (BL-636).
- **Two adapters in `VerbWiring`.** `FamilyVerbAdapter` serves every family but one. `OutputVerbAdapter` serves `tee` and
  `split`, which take main output flags of their own and write files, as `join` has its own adapter for its left file.

### How lanes avoid the shared files

- **BL-629 goes first and wires every family in while it is still empty.** It makes the projects, references each from
  `Snip.Miller.UnitLibrary`, and lists each family's catalogue once in `MillerVerbCatalogue`. A port then adds a line to the
  catalogue in its own library and edits nothing shared. No file needs `merge=union` for this.
- The same task takes verb names out of shared tests and makes the lists in `snip --ai-help` from the catalogues.
- Each family has a differential test class of its own in `Conformance/Miller`. Input other than the shared fixture goes
  through standard input.
- `tee` and `split` alone change `MillerVerbCatalogue`, `IMillerFiles` and `MillerDiskFiles` after that.

### Formats

All stay in `Snip.Miller.Formats`, a folder each, because its catalogues make them and a library outside could not be
referenced back. The YAML parser is the exception: it knows nothing of Miller, so it is a library of its own, below.

| Format | Home | Task |
|---|---|---|
| gen (input only) | `Formats/Gen` | BL-620 |
| USV; ASV already matches | `Formats/Abstractions/SeparatorNames.cs`, over CSV-lite | BL-621 |
| DCF | `Formats/Dcf` | BL-622 |
| DKVPX | `Formats/Dkvpx` | BL-623 |
| YAML text to nodes | `Snip.Miller.Yaml` | BL-624 |
| YAML input | `Formats/Yaml/Input` | BL-625 |
| YAML output | `Formats/Yaml/Output` | BL-626 |
| recutils | `Formats/Recutils` | BL-627 |
| box | ported (ADR-0189) | - |

- **BL-620 gives each format's folder a reader and a writer registration** that say how to make it, or that it is not
  ported. The catalogues read them, so a port edits only its folder. It also adds the settings all of them need.
- **recutils is last on purpose.** The tests of the "not yet ported" answer need a format that is not ported, and the 100%
  coverage gate needs those tests. BL-627 ports the last one and removes the answer. BL-628 does the same for verbs, where
  BL-629 lets a test leave a verb out instead.

### Security

- **Only `tee` and `split` write files or start a program** (`case` changes letter case). Everything they do goes through
  `MillerDiskFiles` and `MillerProcesses`, which ask `SideEffectGate` (ADR-0213). `split --folder` also makes a folder:
  a new kind of write, which asks the gate too. BL-618 lets differential tests compare the files written.
- `split -g` puts data in file names. mlr escapes it unless `-e` is given; the port is tested with `../`.
- YAML input is untrusted: the depth limit and the alias limit of mlr's YAML library are part of the port, not extras.
- `template -t` reads a file the user names, which ADR-0213 allows.

## Order

BL-629, BL-636, BL-618, BL-620, BL-621 and BL-624 can start at once. The verb families follow BL-629, the formats BL-620.
`Verbs.Sampling` and `Verbs.BootstrapCi` also wait for BL-423, which ports Go's random numbers: before it nothing they
print can match mlr. Where two of these tasks name the same file, one depends on the other. Earlier tasks name some
of the same files (`MillerRun.cs`: BL-531, BL-551, BL-579; `MillerRecordStream.cs`: BL-517, BL-532; `Formats/Abstractions`:
BL-490; `Formats/Json`: BL-607; `MillerHelp.cs`: BL-425; `MillerFormatSettings.cs`: BL-577); the board runs those one at a time.

## Consequences

- Eleven verb libraries and one YAML library, each with its test project, make the solution build longer. One library
  with eleven folders would build faster, but its catalogue and project file would be shared by every lane.
- A verb that calls a DSL built-in inherits its known differences, and is put right with it.
- Ten verb ports wait for BL-629, so it is High priority.
