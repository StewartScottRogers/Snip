# Snip.Miller.Help.UnitLibrary

The texts of `mlr help` in mlr 6.24.0: main flags, DSL functions, DSL keywords, colours, file formats, the topics that never change and the JSON help. Part of the Miller port behind `snip data`.

- The texts are under `Assets/`, copied from the pinned mlr 6.24.0's own output, never from its source. In each file a line
  `=== name` starts the entry of that name, and `MillerHelpAsset` reads them.
- `MillerFunctionHelp` takes the names, their classes and so the order from `MillerFunctionNameTable`; the asset only gives
  each name its text. `Keywords.txt` lists the words mlr's help describes, which are not all the words the DSL lexer
  reserves (`null` and `Inf` have no help).
- `Flags.txt` holds each section's heading and introduction, then its flags with their argument and the one-line description
  of `mlr help flag`; `MillerFlagHelp` wraps it as `mlr help flags` does. `FormatConversionFlags.txt` holds the flags mlr's
  sections leave out (`--c2p` ...), in the order of its table and twice where that has one twice. Aliases come from `MillerMainFlagNames`; a test fails when a flag is in the parser's
  table and not in these files, or the other way round.
- mlr colours the name that heads a verb's, function's, keyword's or flag's text, and a section's heading: a text takes a `heading`
  function for it, or comes in two parts (`MillerFlagHelpEntry`).
- `MillerJsonHelp` answers `help --as-json` and `MLR_HELP_JSON` (ADR-0551). `Catalog.json` is the output of `mlr help --as-json`
  and `CatalogIndex.json` of `mlr help --as-json --index`; entries asked for by name are cut out of the catalogue's text.
- This library gives texts. Which main flag or help topic snip has ported, and so what is answered "not yet ported", is decided in
  `Snip.Miller.UnitLibrary` (ADR-0269).
- Miller is BSD 2-Clause (ADR-0003), so its help may be reproduced; the notice ships with `Snippy.Miller`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
