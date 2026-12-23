---
id: BL-529
title: Highlight bat's own syntax test sources as bat does where snip view still differs
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Highlighting, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Definitions, Original/Bat/Snip.Bat.Syntax.UnitTests/Highlighting, Original/Bat/Snip.Bat.Syntax.UnitTests/Definitions, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Mapping/SyntaxSelector.cs, Original/Bat/Snip.Bat.Syntax.UnitTests/Assets/BundledPatternsTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions, Documentation/Product/Upstreams/Bat.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-529 — Highlight bat's own syntax test sources as bat does where snip view still differs

## Goal

snip view -f prints bat 0.27.0's bytes for the files of bat's own tests/syntax-tests/source whose syntax Snip bundles.

## Context

Measured in BL-292 (ADR-0190) with -f --style=plain --theme=Dracula, COLORTERM=truecolor, over the 252 files at tag v0.27.0: 224 match. 14 of the 28 others need a syntax with no licence (ADR-0044) and stay. The rest, as differing lines of all and the first: Bash/batgrep.sh 3/512 at 485, Cabal/semantic.cabal 97/248 at 106 (`, aeson ^>= 1.4`), CoffeeScript/coffeescript.coffee 13/392 at 23, Email/test.eml 2/17 at 5, Git Ignore/LICENSE.md 27/235 at 183 (indented lines after a list), Lean/LICENSE.md 1/231 at 4, LiveScript/livescript-demo.ls 10/84 at 1 (`=` before an arrow), Makefile/Makefile 48/386 at 240 (a recipe's `@echo` gets no shell highlighting), Markdown/example.md 5/40 at 12 (`* List` is cut after the space), OCaml/syntax-test.ml 2/84 at 21, Robot Framework/recipe141 12/32 at 3, SLS/test.sls 12/58 at 20 (Jinja2 inside YAML; check whether it needs the unlicensed Jinja2), Solidity/ERC721.sol 151/377 at 5, Syslog/example.syslog 15/18 at 2. They are likely few causes in the line parser or the pattern translator: compare the scopes with syntect v5.2.0's parser.rs (MIT). Ten patterns still do not compile in .NET (\g<1> calls and nested quantifiers in Regular Expressions (Elixir), \g<1> in PowerShell, \p{Print} in Salt State) and so never match.

## Acceptance criteria

- [x] Each listed file whose syntax and embedded syntaxes Snip bundles prints bat 0.27.0's bytes with -f --style=plain --theme=Dracula, or its remaining cause is in KnownDifferences.txt; each cause fixed has a unit test in Snip.Bat.Syntax.UnitTests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

- Touches widened: SyntaxSelector.cs (a first-line search must survive the new time limit), BundledPatternsTests.cs (new), and the ADR and upstream documents. No task in Doing names them.
- Measured again before the change: 251 files found, 28 differ, the same files as in BL-292. The causes were in the parser and its loader, not in single syntaxes; ADR-0314 lists them. bat 0.27.0 pins syntect 5.3.0, not 5.2.
- After: 13 of the 14 listed files print bat's bytes. SLS/test.sls needs Jinja2, which has no licence (KnownDifferences.txt).
- All patterns of the bundled syntaxes compile in .NET. Characters past U+FFFF in one-character patterns still differ: BL-763.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d8901fbd 4deda7fa.
- 2026-12-23: Doing -> Done. 13 of the 14 listed files print bat 0.27.0's bytes; SLS/test.sls needs the unlicensed Jinja2 syntax (KnownDifferences.txt). BL-763 holds the follow-up.
