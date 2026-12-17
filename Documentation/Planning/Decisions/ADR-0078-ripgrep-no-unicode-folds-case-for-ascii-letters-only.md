# ADR-0078: ripgrep's --no-unicode folds case for ASCII letters only

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-073)

## Context

rg 16.0.0's `--no-unicode` folds case under `-i` for ASCII letters only (`rg --no-unicode -i 'ée'` does
not match `Ée`, exit 1) and reads `\W`, `\D` and `\S` inside a class as ASCII, so `[\W]` matches `é`. Snip's
matcher runs on .NET's `Regex` with `RegexOptions.IgnoreCase`, which folds every letter, and .NET also folds
the long s (U+017F) into `s` and the Kelvin sign (U+212A) into `k`.

## Decision

`ExpressionRewriter` keeps `RegexOptions.IgnoreCase` and, under `--no-unicode`, rewrites the expression:

- a non-ASCII character outside a class (or its escape) is wrapped in `(?-i:...)`, so it matches with its case kept;
- an ASCII `k` or `s` outside a class is guarded by `(?!(?-i:[\u017F\u212A]))`, and `\w` and `\W` outside a
  class match or refuse those two characters exactly;
- `\W`, `\D` and `\S` inside a class become explicit ranges; `[\W]` leaves out U+017F and U+212A, which
  `-i` would otherwise fold into `s` and `k`.

Folding ASCII letters by hand (dropping `IgnoreCase`) was set aside: it needs a tokenizer that skips every
escape payload and group name the Rust translator emits (`\uXXXX`, `\p{...}`, `(?<name>`), a far larger change
for the same answers on ordinary text.

## Consequences

Under `--no-unicode -i`, the long s and the Kelvin sign still differ from rg inside a character class that
names an ASCII `s` or `k` (or `[\W]`, which leaves them out): rg reads its input as bytes there, and those two
characters are the only ones affected. rg refuses a non-ASCII literal inside a class under `--no-unicode`
("Unicode not allowed here", exit 2); snip still accepts one.
