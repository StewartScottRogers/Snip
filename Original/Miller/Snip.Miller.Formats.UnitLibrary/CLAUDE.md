# Snip.Miller.Formats.UnitLibrary

Record readers and writers: CSV, TSV, JSON, NIDX, DKVP, XTAB, PPRINT (fixed-width input too), box, Markdown, YAML (output only so far), and `gen`, which generates records (input only). Part of the Miller port behind `snip data`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Adding a format (ADR-0233)

A format still to port has a folder with a `<Format>ReaderRegistration` and a `<Format>WriterRegistration` whose `Make` function is `null`. To port it, add its reader and writer to that folder and fill in the function: the catalogues take the ported and the unported names from the registrations.


## YAML output

`Yaml/Output` is ported from the emitter and encoder of `go.yaml.in/yaml/v3` 3.0.6, the module mlr 6.24.0 uses. Its emitter files are under the MIT licence, the rest under Apache-2.0 with a NOTICE file; each class names the file it comes from. Match mlr byte for byte, its faults included: `EveryShortText_MatchesMlr` in `MillerYamlOutputDifferentialTests` compares every short text of several character sets, so run it after any change to a quoting rule.
