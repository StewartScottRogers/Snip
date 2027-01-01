# ADR-0561 — snip disk's terminal UI is compared with gdu on Linux under script too

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-767)

## Context

ADR-0310 compares the two terminal UIs in Windows pseudo-consoles only. The harness also drives programs under util-linux's
`script` on Linux, but `PtyDriver` gave no running session to press keys on.

## Decision

- **A session handed out.** `PtyDriver.StartAsync` starts a program whose standard input and output are both the terminal and
  gives its `PtySession`, so `GduScreens` compares gdu and `snip disk` key by key on either system.
- **The same cases and the same guards.** `GduScreenDifferentialTests` runs on Windows and Linux with the same trees, config
  files and list of keys that only look. On Linux both programs get `TERM=xterm-256color`, the type of the pseudo-terminal.
- **Each system's own numbers.** On Linux disk usage is the blocks a file or directory occupies, on Windows gdu takes a file's
  size, so a few waits name a size of each system. They assume blocks of 4,096 bytes. What is compared is still gdu against snip.

## Consequences

- The other screen comparisons of `Conformance/Gdu` stay Windows only: they need NTFS, a stand-in shell built for Windows or
  keys that delete, guarded in ways written for Windows.
- macOS has no pseudo-terminal driver, so the tests do not run there. Without the pinned gdu, as in CI, they end Inconclusive.
