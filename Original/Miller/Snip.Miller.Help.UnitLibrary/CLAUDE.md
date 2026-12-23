# Snip.Miller.Help.UnitLibrary

The texts of `mlr help` in mlr 6.24.0: DSL functions, DSL keywords, colours, file formats and the topics that never change. Part of the Miller port behind `snip data`.

- The texts are under `Assets/`, copied from the pinned mlr 6.24.0's own output, never from its source. In each file a line
  `=== name` starts the entry of that name, and `MillerHelpAsset` reads them.
- `MillerFunctionHelp` takes the names, their classes and so the order from `MillerFunctionNameTable`; the asset only gives
  each name its text. `Keywords.txt` lists the words mlr's help describes, which are not all the words the DSL lexer
  reserves (`null` and `Inf` have no help).
- This library gives texts. Which verb or format snip has ported, and so what is answered "not yet ported", is decided in
  `Snip.Miller.UnitLibrary` (ADR-0269).
- Miller is BSD 2-Clause (ADR-0003), so its help may be reproduced; the notice ships with `Snippy.Miller`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
