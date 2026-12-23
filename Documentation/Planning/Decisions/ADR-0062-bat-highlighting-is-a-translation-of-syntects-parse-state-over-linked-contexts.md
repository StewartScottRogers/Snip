# ADR-0062: bat's highlighting is a translation of syntect's parse state over linked contexts

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-107)
- Changed in part by ADR-0314

## Context

bat 0.27.0 highlights through syntect 5.2, whose `src/parsing/parser.rs` (MIT) turns each line into
`(index, ScopeStackOp)` pairs and carries a stack of contexts from line to line. The definitions that
`Snip.Bat.Syntax.UnitLibrary/Definitions` loads (ADR-0051) still hold context references by name,
scope or file, and `embed` as its own operation, where syntect links them before parsing. bat shows
colours, not scopes, so scopes cannot be measured from the pinned binary; they follow syntect's source.

## Decision

`Snip.Bat.Syntax.UnitLibrary/Highlighting` holds:

- `LinkedSyntaxSet`: links a set of definitions as syntect's `SyntaxSet` does. Named, inline,
  `scope:` and file references resolve (the last syntax wins a scope or name both answer); a
  reference that does not resolve is skipped in an `include` and fails with
  `SyntaxHighlightingException` only when a line pushes or sets it, as syntect fails at parse time.
  Each syntax starts in syntect's `__start` context, which pushes `__main` (the syntax's scope as
  meta content scope, including `main`); a `scope:` or file reference with no `#context` also reaches
  the other syntax's `__main`, so embedded text carries the embedded syntax's scope. The prototype is
  attached to every context that includes it, except the prototype, `with_prototype` contexts and
  every context the prototype includes, pushes or sets (syntect's `recursively_mark_no_prototype`).
  `embed` becomes syntect's push of an escape context (`embed_scope` as meta content scope, the escape
  with `escape_captures` popping it) and the embedded context, with a `with_prototype` of the escape as
  a lookahead that pops; a pattern's own `with_prototype` replaces that lookahead, as in syntect.
- `SyntaxLineParser`: syntect's `ParseState` - the best match is the earliest, ties going to
  `with_prototype`s (bottom to top), then the context's prototype, then the context; meta scope
  operations follow `push_meta_ops`, captures are ordered outer first; empty matches with no
  operation are never chosen; a non-consuming pop after a non-consuming push advances one character
  (a surrogate pair counts as one); back-references in a pushed context's patterns are filled with the
  escaped text the push captured; the per-line search cache is kept because it decides some answers.
- `ScopeStack` and `ScopedTextSplitter`: apply the operations (push, pop, clear, restore) and cut a
  line into runs of text with the scopes in effect, for the Themes part.

Indices are UTF-16 character indices, not syntect's byte indices; the runs of text are the same.

`pop: N` with N above 1 (Sublime Text 4) is not in syntect 5.2. Snip pops N contexts: the top
context's meta content scope goes before the match, the rest of each popped context's meta scopes after
it, with each one's cleared scopes restored. A pop never removes the start context, where syntect
would fail.

## Consequences

Scopes match syntect's for every operation, pinned by unit tests on definitions written for them,
derived by hand from syntect's source. Where syntect differs from Sublime Text (an escape that does not
cut off an earlier embedded match, a `set` giving the matched text both contexts' meta scopes), Snip
follows syntect, since that is what bat runs.
