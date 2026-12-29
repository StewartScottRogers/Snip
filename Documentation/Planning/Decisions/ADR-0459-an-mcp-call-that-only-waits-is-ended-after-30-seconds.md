# ADR-0459 — An MCP call that only waits is ended after 30 seconds

- **Status:** Accepted; amends ADR-0348 and ADR-0353; amended by ADR-0580
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-862)

## Context

A command that opens a named pipe without a writer waits until one comes, as its upstream does. At a command line the user sees that and
presses Ctrl+C. Through the MCP server the call was never answered and kept one of the 16 places (ADR-0348), so 16 such calls left the
server refusing every other until the client cancelled them.

Measured on Linux (.NET 10 in a container), `p` a pipe without a writer. These calls were never answered:

| Tool | Arguments |
|---|---|
| `snip_disk` | `-np -f p`, `-f p`, `-np -X p d`, `--config-file p d` |
| `snip_json` | `. link` (a symbolic link to `p`), `-n --slurpfile x p 1`, `-f p j` |
| `snip_data` | `--icsv --ojson cat p`, `--icsv --ojson put -f p j` |
| `snip_csv` | `csvcut -c 1 p` |
| `snip_view` | `p` |
| `snip_search` | `a p`, `-f p d` |

`snip_duplicates p j` skips the pipe and `snip_list p` lists it. `snip_find` has no ported option that reads a file, and `snip_fuzzy` was not measured.

## Decision

- **The server ends a call whose worker process has used less than 50 ms of processor time in 30 seconds.** It looks every 5 seconds. The
  answer is an error that names the likely causes, and nothing of the output is returned.
- **What the call waits for does not matter**: a pipe without a writer, one whose writer is silent or never closes it, a terminal, a network
  drive that does not answer, in any command and any option, also one ported later.
- **The process is ended**, as for a cancelled call (ADR-0353), so the thread that waits, its handles and its memory go with it.
- **Not refused before it is opened.** Every place in ten ports that opens a file would have to ask, and a new one would be missed. A check of
  the name can be passed with a regular file that a pipe then replaces. A pipe can be opened without waiting, but one with a silent writer
  then waits in the read.
- **Not a limit on the whole time of a call.** A search of a large disk may take long, and an agent that wants it waits.
- **30 seconds**, because the MCP TypeScript SDK gives up on a request after 60 by default, and a disk that has to spin up takes less.
- **Samples are counted, not time**, so a computer that slept does not end the calls it had in progress.
- **A worker looks once a second whether its server still runs**, off Windows. The runtime's own wait looks ten times a second, and that alone
  used 30 to 90 ms of processor time in 15 seconds. Now a waiting worker used 0 to 20 ms in 20 seconds. After its server was killed, no worker was left a second later.
- **The command line and the .NET API wait as before**, as the upstreams do.

## Consequences

- Measured on Linux with the calls above, also with a silent writer and with `snip_search --ignore-file p`: each was answered with the error, at most 48 seconds
  after it was sent, on a busy computer; calls before, between and after were answered; and cancelling a waiting call ended its process at once. Over three rounds of 16
  calls the server's handles stayed at 222 to 228 and its threads fell back after each round.
- For up to about 30 seconds 16 waiting calls still make the server refuse others, with the message of ADR-0348. A client can take the places again and again; it can
  do that with calls that work, too.
- A pipe whose writer keeps sending is work, not a wait, if reading it takes 50 ms in 30 seconds. One line a second into `snip_json` lay near that
  bound: that call was ended after some 100 seconds in one run. An endless pipe that is read fast ends at the limits on output or memory, or is cancelled, as before.
- A call on storage so slow that it uses less than 50 ms of processor time in 30 seconds is ended although it gets on. That is some
  tens of file operations a second.
- `snip` at the command line was measured too: eight of the commands above still waited after 45 seconds.
- Not measured: macOS, a native AOT build on Linux, a terminal, and a network drive that does not answer.
