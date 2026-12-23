# ADR-0272: jq programs are parsed by Snip's own loop, over tables derived from jq's grammar

- Status: Accepted; supersedes the parser and table parts of ADR-0097
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-680), carrying out Stewart's choice in BL-642 (ADR-0270)

## Context

ADR-0097 ran a C# translation of GNU Bison's parser skeleton over the compressed tables Bison generated for
jq. BL-642 decided to replace the translation with Snip's own code. What users see must not change: the trees,
jq's syntax errors with their "expecting" lists and spans, which errors follow the first, and the stack limit.
Those follow from an LALR(1) automaton and yacc's error recovery, so a recursive descent parser could only
guess at them, and it would recurse on the program's nesting.

## Decision

- **The grammar is jq's.** `JqGrammar`, in the parser's unit tests, holds the tokens, precedences and rules of
  `src/parser.y` at tag jq-1.8.2 (MIT, already in `THIRD-PARTY-NOTICES.txt`).
- **Snip derives the tables.** `LalrAutomaton` builds the LR(0) states and spreads the lookaheads between them,
  as compiler textbooks describe; `DerivedParserTables` settles conflicts by precedence and gives each state
  its most frequent reduction as the usual action. Both are test code. `JqParserTables` holds the result: one
  row per state, equal rows once, with no other compression. A test derives the tables again and compares
  them, so they cannot drift from the grammar. Deriving them at each start instead would cost every run time.
- **The loop is Snip's.** `JqProgramParse` reads, reduces, accepts or recovers, with its stack on the heap.
  Four rules decide what an error looks like:
  - a state whose row lists no terminal reduces without taking the next token, so a bad escape is reported
    only when its token is needed;
  - an error lists the terminals the state's row lists, and none when there are more than four;
  - after an error, the stack is cut back to a state that takes the `error` symbol, which spans what was cut
    and the unexpected token. Further errors are quiet until three tokens were read, and a token that fails
    again before any was read is dropped;
  - the 10,000th stack entry is `memory exhausted` at the last token taken, and ends the parse.
- Rules are numbered from 0 in the grammar's order, in `JqGrammarActions` too.
- ADR-0097's other parts stand: the actions, the tree, how errors render, and the constant checks.

## What was consulted

- Read: jq's `src/parser.y` and `tests/*.test` at jq-1.8.2, Snip's own lexer, syntax tree, grammar actions and
  tests, ADR-0097's summary of the old design, the declarations and comments of the old `JqParserTables` (not
  its numbers), and the output of the pinned jq-1.8.2 binary.
- Not opened: `JqLalrDriver.cs`, which was deleted unread, Bison's skeleton, and jq's generated
  `src/parser.c`.
- The code was written by Claude, a language model, from general knowledge of LALR(1) parsing and yacc's error
  recovery. No text on either was looked up, and that general knowledge has no list of sources.

## Evidence

Measured on 2026-12-23. The parser before the change was built and kept, and both parsers' trees with every
node's span, errors and rendered text were compared:

| Programs | Count | Different |
|---|---|---|
| Every line of jq's own test files | 1,937 | 0 |
| The strings of the jq conformance and parser tests | 517 | 0 |
| Every state of the automaton followed by every token, alone and with more tokens after it | 36,850 | 0 |
| Random programs from the grammar, whole, with tokens changed, and with bad escapes | 29,572 | 0 |
| Random tokens | 9,676 | 0 |
| 24 kinds of nesting at depths up to 100,000, most of them around the stack limit (errors only) | 2,406 | 0 |

4,288 of the programs in the first five rows parsed without an error.

8,776 of these programs, all of the first two rows and every twelfth of the rest but the nesting, also ran through
the pinned jq. It reported the same errors for all but one, where the old parser differed in the same way: jq drops
an unused definition before it checks that module metadata is constant (noted in BL-237). For another 309 jq reported
an error found after parsing, such as a missing module.

## Consequences

- No code or table in `Snip.Jq.Parser` comes from Bison, and its entry left `THIRD-PARTY-NOTICES.txt`. The old
  code stays in git's history.
- A newer jq means editing `JqGrammar`, running `JqParserTablesTests`, pasting the arrays the failing test
  prints into `JqParserTables.cs`, and matching `JqGrammarActions` to the new rules.
