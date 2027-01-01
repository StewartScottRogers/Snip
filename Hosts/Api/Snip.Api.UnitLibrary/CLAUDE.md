# Snip.Api.UnitLibrary

SnipClient: runs Snip commands in-process from .NET code and test suites, returning exit code, standard output and standard error.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- Commands run side by side in one process, each on a thread of its own (ADR-0588). State a run changes belongs to the run: a field
  of it, `AsyncLocal` or thread static, never a shared static that is not safe for that.
