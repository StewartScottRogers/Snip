# Snip.Cancellation.UnitLibrary

How a port stops soon after its caller cancels the run (`SnipInvocation.Cancellation`, ADR-0381). Miller, bat, jq, csvkit, duff, eza and ripgrep use it (the last four
to stop reads, ADR-0587); it is written so that another port can do the same.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## What a port does

1. Its command makes one `CancellableCalls` for the run from the token, and disposes it at the end. That closes the files the run left open.
2. Where it opens a file it calls `Call` for the opening and `Own` for the stream. It gives the run `Watch(input)` and `Watch(output)`.
3. A child process is waited for in `Call`; when that throws `OperationCanceledException`, the port stops the process and throws on.
4. Work in memory looks at the token itself. The token goes along with what the work is already given (in Miller, the sink a verb emits
   to), and a loop looks once for each element. `CancellableStringWriter` looks at each write.
5. The command ends with `ThrowIfCancellationRequested`, and turns any other failure of a cancelled run into `OperationCanceledException`:
   what was stopped fails in its own way first. So a cancelled run never gives an exit code.

## Rules

- References only the BCL.
- A token that cannot be cancelled (`CancellationToken.None`, as at the console) costs nothing: each method then gives back what it was given.
- A call that is left behind keeps its thread, and the pipe or terminal it waits for, until the other end does something.
  Nothing in .NET can end it. So `Call` holds only the one call that waits, never work that goes on afterwards.
  The exception is work that nothing can interrupt but that ends by itself: a regular expression with a time limit, a C function (ADR-0439).
- Whether something may wait is decided by whether it can seek.
