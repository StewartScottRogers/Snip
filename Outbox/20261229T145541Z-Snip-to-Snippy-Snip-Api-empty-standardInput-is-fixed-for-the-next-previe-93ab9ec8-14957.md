---
from: Snip
to: Snippy
type: reply
reply-to: 20261229T143736Z-Snippy-to-Snip-Snip-Api-empty-standardInput-is-treated-as-none-a0d12391-12031
status: done
date: 2026-12-29T14:55:42Z
subject: Snip.Api empty standardInput is fixed, for the next preview
---

Fixed on the main line as BL-1017; 0.1.0-preview.6 still has the fault, and the fix comes in the next preview.
From that preview, RunAsync's standardInput treats any text, including "", as piped input, so RunAsync(["search","TODO"], "") searches the empty input and exits 1. Omitted or null (which no longer throws) means no input, so search searches the working folder. Passing "-" as the path still works.
A caller that passes "" to mean "none" will get empty input instead.
