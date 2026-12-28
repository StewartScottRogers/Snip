# ADR-0563: On Linux and macOS fd, rg, bat, fzf and gdu start every program with UnixSpawn

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-998)

## Context

.NET's `Process` has one text for the file and for `argv[0]`, so under ADR-0380 a program found where the bare name could find another
file saw its full path, and a bare name left the search to be done again at the start. Measured on Linux with a program that prints its
`/proc/self/cmdline`: fd 10.5.2, rg 16.0.0, bat 0.27.0, fzf 0.76.0 and gdu 6.0.0 give a program the name as it was given. fzf's `become`
gives the path it found. A script is given the path as the search built it (`dir/name`, and the name alone for an empty directory of
`PATH`).

## Decision

- Off Windows a `PreparedStart` is a `UnixSpawnRequest`: the file found, and apart from it the arguments from `argv[0]` on.
  `SpawnedProgram` makes the pipes, `UnixSpawn` starts the program, and a thread takes its end with `waitid` and `waitpid`.
- Every text reaches the program as the bytes `PathBytes` holds, so `ByteKeepingCommandLine` (ADR-0469, ADR-0473), which went through
  `/bin/sh`, is removed.
- fzf's terminal streams are `/dev/tty`, opened here and given to the program; no `/bin/sh` stands between.
- gdu's thrown-away output goes to `/dev/null`, as Go gives a command whose output nobody reads.
- glibc before 2.29 cannot start a program in another directory (fd's `--base-directory`). There `/bin/sh` changes to it and becomes the
  program, which then sees its path as its name.
- `ripgrep` is moved too, though the task did not name it: it gave `Process.Start` bare names.

## Consequences

- The file the search found is the one that starts, under the name the upstream gives it.
- `ProgramStartName` is used on Windows only, by fzf, gdu and rg (BL-1000).
- This replaces what ADR-0380 says of the name a program sees, for these five on Linux and macOS. Miller already started this way (ADR-0321),
  except its fallback for an old C library.
