# ADR-0602 — snip-mcp is switched off by one file, and goes off line when no worker starts

- **Status:** Accepted
- **Date:** 2027-01-01
- **Decided by:** Claude under Stewart's delegation (BL-1054)

## Context

Stewart approved ohreallymedia's `Standards/Compatibility.md` on 2027-01-01. Point 3 asks for a switch outside the host that
turns all our tools off, and for a tool to turn itself off after three failures. The Chief of Staff named the file.

## Decision

- While `%LOCALAPPDATA%\darkfactory\tools-off` (without `LOCALAPPDATA`, `~/.local/share/darkfactory/tools-off`) is there,
  `snip-mcp` starts and lists its tools, and answers every call with a tool error that names the file. It looks at each call, so
  the switch needs no restart. The host sees a working server.
- A failure of the tool is a call for which no worker process could be started. After three in a row the server starts no more
  until it is started again. A command that fails, crashes or runs out of memory is not one: its input caused it, and its worker
  alone ends (ADR-0353).
- The count is kept in memory. A call writes nothing (ADR-0213).
