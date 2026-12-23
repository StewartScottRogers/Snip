# ADR-0051: bat's syntax definitions are read by a hand-written YAML subset reader and an Oniguruma-to-.NET pattern translator

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-106)
- Changed in part by ADR-0314

## Context

bat highlights through syntect, which loads `.sublime-syntax` files (YAML) in `src/parsing/yaml_load.rs`
and runs their patterns with Oniguruma in its Ruby syntax. Snip is base class library only: no YAML
package and no Oniguruma.

## Decision

`Snip.Bat.Syntax.UnitLibrary/Definitions` holds:

- `YamlSubsetReader`: the YAML that `.sublime-syntax` files use - a `%YAML` directive and `---`, block
  mappings and sequences indented with spaces (a sequence may sit at its key's indentation), plain,
  single- and double-quoted scalars, literal and folded block scalars with `-`/`+` chomping, single-line
  flow sequences and mappings, comments, duplicate keys refused. Left out, each failing with the line:
  tabs as indentation, multi-line quoted or plain scalars, flow collections over several lines, block
  scalar indentation indicators. Anchors, aliases and tags are read as plain text.
- `SyntaxDefinitionLoader`: syntect's model - `name` (else the file name), `scope` (required),
  `file_extensions`, `first_line_match`, `hidden`, `variables`, `contexts` (with `main` required);
  context items `meta_scope`, `meta_content_scope`, `meta_include_prototype`, `clear_scopes`, `include`,
  `match` with `scope`, `captures`, `push`, `set`, `pop` (true or a count), `embed` with `escape`,
  `embed_scope`, `escape_captures`, and `with_prototype`. As in syntect, `pop` wins over `push`, `push`
  over `set`, `set` over `embed`; a push value whose first item is a name, or a sequence starting with
  a mapping, is a list of contexts, otherwise one anonymous context. `{{name}}` is substituted
  recursively when a pattern is loaded; a variable that is undefined or refers to itself fails naming
  the pattern's line (Snip's choice: failing loudly beats a silently wrong pattern).
- `OnigurumaPatternTranslator`: rewrites what .NET lacks or reads differently - `\h`/`\H`; `\p{...}`,
  `\P{...}`, `\p{^...}` and `[:name:]` POSIX brackets (alpha, alnum, digit, upper, lower, space, blank,
  punct, cntrl, xdigit, word, ascii; other names such as general categories pass through); `\x{...}`;
  possessive `*+ ++ ?+` as atomic groups; Ruby's `{,n}`, and `{n}+`/`{n}?`, which Ruby reads as a
  quantified group, not possessive or lazy; and Ruby's `(?m)`, which is .NET's `(?s)`. `^` and `$` match
  at every line break in Ruby, so patterns compile with `RegexOptions.Multiline`. Everything else
  (`\A`, `\z`, `\Z`, lookaround, named groups and backreferences) is copied. `SyntaxRegex` translates and
  compiles on first use, as syntect compiles lazily. A construct .NET cannot express (`\H` inside a
  class, a multi-category negation inside a class, `\K`, subexpression calls, class intersection) is
  copied unchanged, so compiling it fails rather than matching something else.

## Consequences

The parsing side matches syntect's model without a package. The Oniguruma semantics come from
Oniguruma's own `doc/RE`; they were not measured through bat 0.27.0, because bat runs a syntax only from
its built cache and its bundled syntaxes are not yet licence-cleared (BL-105). Highlighting will measure
them end to end against the pinned binary.
