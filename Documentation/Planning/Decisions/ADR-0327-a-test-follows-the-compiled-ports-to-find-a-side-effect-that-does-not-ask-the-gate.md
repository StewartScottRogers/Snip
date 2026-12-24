# ADR-0327 — A test follows the compiled ports to find a side effect that does not ask the gate

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-586)
- **Amends:** ADR-0213, whose consequence "nothing checks that by itself" no longer holds

## Context

ADR-0213 lets an MCP call only read: each place that writes a file, starts a program or opens the terminal asks `SideEffectGate` just
before. Nothing found a new place that does not ask.

## Decision

**A fast test in `Snip.Composition.UnitTests` reads the compiled libraries and follows their calls** (`ProductionSideEffectTests`, with
`SideEffectAudit/`). It uses `System.Reflection.Metadata`, which is in the base class library.

| What each way misses | Reading sources | Reading assemblies |
|---|---|---|
| Aliases, `using static`, method groups, `new()` of an inferred type, overloads | Needs a C# compiler to resolve them; text search misses or guesses | Every call names its method |
| Whether the access given to an open is a constant | Needs constant folding by hand | A constant is a number in the code |
| Code for another system | Sees it | Sees it: no port has `#if`, so each build holds every system's code |
| Names of files and lines | Has them | From the portable PDB beside each assembly |

- **What is not known to read counts as a side effect.** For the types that can write or start something, the members that only read are
  listed; any other member, a new overload too, is a side effect. So is every native function that is not listed as harmless.
- **The question must come before the call on every way to it, and its answer must be looked at.** Each method that asks is followed
  branch by branch, through `await`, `yield` and exception handlers. A question after the call, on one branch, ignored or swallowed by a `catch` does
  not count, nor does one elsewhere in the file.
- **It follows calls between methods**, also through interfaces, delegates and lambdas. A method that does not ask is accepted only
  when everything that reaches it asked first; an object's methods are, when the object is only made after a question. A method that opens
  a file with an access its caller chooses is judged by what each caller gives.
- **An exception is one method and one call, with its reason**, in `AllowedSideEffects.cs`. One that matches nothing any more fails.
- **Small samples prove it.** `UngatedSamples` has a method per kind of ungated call, and the test must report exactly those; `GatedSamples`
  has the ways the ports ask, and it must report none.

## Consequences

- A port that adds an ungated side effect fails a fast test with the file, line, method, call and how a run gets there.
- **What the test still cannot see:**
  - whether a listed reason is, or stays, true, and a second call of the same function in a method that is listed for it;
  - a method of .NET or a harmless-listed native function that writes and is not in the catalogue;
  - an object or a delegate made in a run that was allowed and used in a later one that is not, and an object made only through `new T()`
    where the same type is elsewhere made only after a question;
  - whether the question names the right file or program: any question to the gate counts;
  - the hosts and `Snip.Cli`, which are not ports and which no MCP call reaches as a command.
- What reflection, a function pointer or a loaded library calls is not known, so that call itself counts as a side effect. So does
  work started without the caller's `ExecutionContext`, in which the gate would not know that it refuses.
- Correct code can be reported when the finder cannot follow it. Ask the gate nearer to the call; list it only when that is not possible.
