# ADR-0310 — Terminal UIs are compared on Windows in pseudo-consoles running side by side

- **Status:** Accepted; ADR-0561 runs the cases of `GduScreenDifferentialTests` on Linux too
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-533)

## Context

ADR-0196 left `snip disk`'s terminal UI compared with gdu 6.0.0 by hand, on Windows. The differential tests of `snip fuzzy`
(ADR-0161) have a pseudo-terminal, but it is util-linux's `script`, so Linux only, and it belonged to the fzf tests.

## Decision

- **One harness.** `Conformance/Harness/Snip.Conformance.PseudoTerminal.IntegrationTests` holds the fzf tests' driver and its own
  tests, moved. `PtySession` is what every pseudo-terminal shares: the bytes replayed into `AnsiScreen`, the waits for a
  screen, the keys, the answer to a cursor position request. `ScriptPtySession` is `script`; `ConPtySession` is Windows'
  pseudo-console (ConPTY) through `kernel32`. It is an IntegrationTests project because it uses `AnsiScreen`, which is part of the fzf port, and
  only tests may reference a port (ADR-0004). `AnsiScreen` gained erase character (`ESC[nX`), which ConPTY writes.
- **Side by side.** `GduScreens` runs gdu and `snip disk` at once on one tree. After each key it waits until both show a text or
  state that the key brings, and that gdu's screen did not show before, then until the two screens are the same. No wait is a
  fixed time, so a slow computer makes the tests slower and not wrong. A test that never finds them the same fails with the cells that differ.
- **What is compared.** The character, colours and attributes of every cell; of a blank cell only the background, underline,
  reverse and strikethrough, since ConPTY gives it whatever text colour it wrote last. At the end, the exit code and the screen left behind.
- **Nothing can be harmed.** gdu's UI deletes files and starts programs. `GduScreens` sends only the keys on a list of those that
  look or scan again; the tree, the config file and the home directory are in a temporary directory; the config file disables deleting,
  viewing and starting programs, but in the one case that compares the help without that. Each program runs in a job
  object that Windows ends when the session, or the test process, ends. Every case also checks that the tree is as the test left it.
- **A scan of three seconds** makes gdu ask before it quits. Every case passes `--no-confirm-quit`, so that question is not compared.

## Consequences

- The tests end Inconclusive elsewhere than on Windows, and without the pinned gdu, as in CI.
- The known differences are passed over by rule, not by leaving out a screen: the ` (not ported)` marks of the help, and where a
  path too long for the terminal is cut off (BL-574).
- Not compared: the progress of a scan, the box gdu shows while it reads an export, the cursor, the terminal's title, and every key that
  changes something.
