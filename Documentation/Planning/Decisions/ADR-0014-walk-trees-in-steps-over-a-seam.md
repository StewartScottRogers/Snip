# ADR-0014 — Walk trees in shared steps, and identify files with a native call

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

`Snip.Walk` serves every file-walking port. The ports need a fast parallel walk and, for sorted output and
tests, a predictable one. Following links needs loop detection, and staying on one file system needs its number;
System.IO exposes neither an inode nor a device number. ripgrep's source was closed (ADR-0003: its licence is not
recorded yet), the machine had ripgrep 15.1.0 rather than the pinned 16.0.0, and it had no fd.

## Decision

- One set of steps (`WalkSteps`) visits an entry and lists a directory. `ParallelWalk` runs them on several
  threads over a queue of directories; `OrderedWalk` runs them on one thread, depth first, in the caller's name order.
- The rules follow the observed behaviour of `rg --files` and `fd`, **measured on the pinned ripgrep 16.0.0 and fd
  10.5.2 for Windows** (BL-041, 2026-12-21; first measured on ripgrep 15.1.0 only):
  - a search root that is a link is followed, whatever the options say;
  - with links followed, a link to a directory it is inside of is reported with that directory and not entered,
    even when it is ignored;
  - a link that cannot be followed is reported. When an ignore rule or hiddenness skips it, fd still reports it and
    ripgrep does not, so `WalkOptions.ReportIgnoredLinksNotFollowed` chooses, and is off unless a port sets it;
  - a directory that cannot be listed is reported and the walk goes on;
  - one at the depth limit is not opened, so it is not reported;
  - a directory on another file system is visited but not entered;
  - a minimum depth hides entries without stopping the descent or hiding problems (fd only; ripgrep has no such option);
  - a broken link given as a root is reported, followed links or not. fd checks its roots before it walks, so there
    the message is its port's;
  - when staying on one file system, a directory that cannot be opened to read its file system is visited, reported
    and not entered, at the depth limit too.
- A file's identity comes from `GetFileInformationByHandle` on Windows, and on Unix from `SystemNative_Stat` in
  `libSystem.Native`, the library the .NET runtime ships. Calling libc directly would need a different structure
  for Linux and macOS, and a different symbol for each macOS processor.
- Problems are data (`WalkProblem`), and each port words them.

## Consequences

Good: both walks share every rule, and no package is needed. Bad: `SystemNative_Stat` is internal to .NET, so an
upgrade may change its layout; the disk unit tests fail on Linux and macOS if it does. That code is excluded from
coverage, which is measured on Windows only. Listing reads each link's target, which costs one call per link.
