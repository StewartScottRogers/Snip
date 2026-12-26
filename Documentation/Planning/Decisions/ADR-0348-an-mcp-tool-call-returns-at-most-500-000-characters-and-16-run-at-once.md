# ADR-0348 — An MCP tool call returns at most 500,000 characters, and 16 run at once

- **Status:** Accepted; amended by ADR-0353 (what a call may hold is bounded too, and a cancelled call is ended) and ADR-0459 (a call that only waits is ended)
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-810)

## Context

`snip-mcp` keeps all a command writes until it ends, then answers with it. The caller is not trusted, and a call of 100 bytes can ask
for any amount (`seqgen --stop 1000000000`). A call of 100 KB with 82 MB of output took the server to 1.8 GB: the text is kept as
UTF-16, copied into a JSON object, and sent twice (ADR-0010), escaped once more each time. Calls run at once (ADR-0006).

What a client can use is far less. Claude Code's documentation (read 2026-12-23) says that it saves a result of more than 50,000
characters to a file, and that a server can raise that to 500,000 at most. Of an error it keeps the first and last 5,000 characters.

## Decision

- **One call returns at most 500,000 UTF-16 characters, standard output and standard error together.** That is the most the client above
  lets a server ask for, and some 125,000 tokens of English. In the reply a character takes at most 14 bytes (a
  quotation mark: 8 in the text, 6 in the structured content), so a reply is at most about 7 MB. Characters are counted, not reply bytes, because the
  caller can reason about them.
- **The writer stops the command.** The write that would pass the limit is not kept, and it and every later write to either stream throw.
  The exception is not an `IOException`, which ports catch for files. The run's cancellation token is cancelled too, for threads that are
  not writing. The answer is built from the writer's own count, so a port that swallows the exception and ends with 0 changes nothing.
- **The answer is an error that says so:** the MCP error mark, exit code 2, no standard output, and on standard error the limit and how
  to ask for less. This adds a second case to ADR-0007's rule that a command that ran is not an MCP error: this one did not run to its end.
- **What was collected is not returned.** Half a JSON or CSV document reads like a whole one, and a client cuts a long error, so the
  sentence that matters could be lost. An agent gets the beginning by asking for it, with the command's own options.
- **At most 16 tool calls are in progress; one more is refused at once** with a tool error that says to call again. A refusal, not a queue:
  a queue holds its requests, of up to 4 MiB each, and behind calls that never end it would hang without a word. Pings and
  cancellations are still read.
- **A call is in progress until its reply is being written, and only the call whose turn it is to write builds its reply.** So a client
  that does not read cannot make replies pile up, and one that has read an answer has room for the next call.
- **The .NET API has no limit.** `SnipClient` collects output the same way, but its caller is the program's own author.

## Consequences

- Measured on Windows (Release build), highest working set: the 82 MB call 1.8 GB before, 67 MB after, and 0.7 s instead of 12 to 17 s.
  Calls within the limit are as fast as before.
- 16 calls at once took 436 MB when each returned 499,000 quotation marks, and 882 MB when each was a `snip data` run that passed the
  limit: Miller holds up to 16 million characters before it writes any (BL-819; ADR-0446 has since cut that memory).
- This bounds what is written, not what a command holds to compute it: `tac` in Miller, or an array in jq (BL-818).
- A command that neither writes nor looks at its cancellation token cannot be stopped, and 16 of them leave no room for others (BL-719
  for `snip data`, BL-820 for `snip json`; both do now, ADR-0381 and ADR-0439).
- A client that wants more than 500,000 characters asks in parts, or runs `snip` in a shell.
