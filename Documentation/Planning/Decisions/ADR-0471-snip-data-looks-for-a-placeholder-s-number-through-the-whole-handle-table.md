# ADR-0471: snip data looks for a placeholder's number through the whole of a command's handle table

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-945)
- **Changes:** how many copies of a stream `WindowsCommandStart` of ADR-0453 makes to get its placeholder's number

## Context

ADR-0453 closes each placeholder in the suspended command and copies the stream to the same number, making up to 1000 copies to get it. Windows gives the number to
the first copy in most starts, but not in all: in some it gives it only after every other free number of the command's handle table. The table reaches the page that
holds the largest inherited number, so in a process with many handles 1000 copies are not enough, and the start failed with `The program could not be given its
standard streams.`

Measured on Windows 11, in a .NET process that ran `tee -p` on 4 threads while `system` started commands on others: 6 of 7 runs of 120 starts had such a failure.
With the number of copies unbounded, the number was always found, after at most as many copies as the table had free places up to the page of the largest number
(506 with numbers near 1900, 2291 with numbers near 8300).

Why Windows does this now and then is not known. Windows does not document the order in which it gives out numbers.

## Decision

As many copies are made as there are numbers up to the largest placeholder's (its value divided by four), and 1000 more.

## Alternatives

- **End the command and start it again.** Not measured. It starts a process for nothing, and whether the next start fares better is not known.
- **A fixed larger number.** Any fixed number is too small for a process with enough handles.

## Consequences

- A start in such a case costs a few system calls for each number up to the largest placeholder's, which is a few thousand in a process with thousands of handles.
