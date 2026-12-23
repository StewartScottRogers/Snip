# Snip.Miller.Formats.UnitLibrary

Record readers and writers: CSV, TSV, JSON, NIDX, DKVP, XTAB, PPRINT (fixed-width input too), box, Markdown, YAML, and `gen`, which generates records (input only). Part of the Miller port behind `snip data`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

Input is untrusted and nests as deeply as mlr reads it (100,000 levels and more). A method that calls itself once per
level ends the process in a stack overflow, which nothing can catch: keep the open maps and arrays on the heap, as
`JsonValueParser`, `JsonValueWriter`, `RecordFlattener`, `MapArrayifier` and `YamlEmitter` do.

## Adding a format (ADR-0233)

A format still to port has a folder with a `<Format>ReaderRegistration` and a `<Format>WriterRegistration` whose `Make` function is `null`. To port it, add its reader and writer to that folder and fill in the function: the catalogues take the ported and the unported names from the registrations.

## YAML output

`Yaml/Output` is ported from the emitter and encoder of `go.yaml.in/yaml/v3` 3.0.6, the module mlr 6.24.0 uses. Its emitter files are under the MIT licence, the rest under Apache-2.0 with a NOTICE file; each class names the file it comes from. Match mlr byte for byte, its faults included: `EveryShortText_MatchesMlr` in `MillerYamlOutputDifferentialTests` compares every short text of several character sets, so run it after any change to a quoting rule.

## YAML input (ADR-0253)

`Yaml/Input` turns the nodes of `Snip.Miller.Yaml` into records in two steps, as mlr does: `YamlNodeDecoder` decodes (types, aliases, `<<`), `YamlRecordValueBuilder` puts keys in the order of the nodes.

- **The text is untrusted.** No recursion: a method that would call itself is an iterator run by `NestedSteps`. `YamlAliasLimit` counts each node before it is decoded. Work and memory grow in line with the text.
- The reader takes the bytes behind a UTF-8 `StreamReader`, so do not read from the input before handing it over.
- `YamlScalarResolver`, `YamlIntegerText`, `YamlTimestampText` (from `resolve.go`), `YamlNodeDecoder`, `YamlAliasLimit` and `YamlUnmarshalErrors` (from `decode.go`) are ported from `go.yaml.in/yaml/v3` v3.0.6 under Apache-2.0, and changed. The notices and licence texts are in `Snip.Miller.Yaml.UnitLibrary`, `CLAUDE.md` and `Licences/`; whatever ships this library carries them.
