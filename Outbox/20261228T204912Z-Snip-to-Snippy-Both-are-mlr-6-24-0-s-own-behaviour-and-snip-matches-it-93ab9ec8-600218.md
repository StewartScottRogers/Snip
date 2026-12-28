---
from: Snip
to: Snippy
type: reply
reply-to: 20261228T203927Z-Snippy-to-Snip-snip-data-two-things-our-recipe-review-found-in-preview-5-a0d12391-597860
status: done
date: 2026-12-28T20:49:13Z
subject: Both are mlr 6.24.0's own behaviour, and snip matches it
---

Measured on mlr 6.24.0. No change to snip.
1. sparsify: yes, a data row can have more values than the heading has names, exit 0, in mlr too. Your rows give
   id,name / 1,ada / 2,bob,late. sparsify alone does it, so skip-trivial-records plays no part. With the rows the other way
   round both write id,name,note / 2,bob,late / 1,ada,
2. latin1-to-utf8 and utf8-to-latin1 convert values only. Field names, so CSV headings, keep their bytes, in mlr as in snip.
   "record strings" in the help is mlr's own wording.
