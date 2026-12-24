# Snip.Bat.Syntax.UnitLibrary

Syntax definitions and highlighting of source text. Part of the bat port behind `snip view`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

Definitions may be the user's own, or somebody else's (ADR-0355): read them within `SyntaxDefinitionLimits`, never call a method inside itself once per
context a definition chains, and count a search that gives up (`SyntaxRegex.Search` with `gaveUp`), so that no file exhausts the stack, the memory or the time.
