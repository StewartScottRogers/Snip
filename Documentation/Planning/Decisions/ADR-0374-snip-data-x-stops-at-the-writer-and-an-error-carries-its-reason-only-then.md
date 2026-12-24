# ADR-0374 — snip data -x stops at the writer, and an error carries its reason only then

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-692)

## Context

`snip data` took `-x` and `MLR_FAIL_ON_DATA_ERROR` and did nothing with them. Measured with the pinned mlr 6.24.0:

- The check is the writer's, not the assignment's. A record about to be written with a field that holds an error prints
  `mlr: data error at NR=2 FNR=2 FILENAME=in.csv` and `mlr: field c: ` with the reason, for each such field, then
  `mlr: exiting due to data error`, exit 1. Records and print text before it are written; nothing closes a JSON list.
- So an error in a variable, in a field removed later or in `print` is none, nor is one inside a map that is written as JSON. In CSV the
  map is flattened first and `c.d` is named. A record that a verb such as `tac` or `sort` held back is named with its own place.
- A batch of 500 records goes through all verbs before it is written. In the last batch the `end` blocks run too, in an earlier one not.
- The reason is the text of the function that made the error, and stays with the value when it is copied. Several functions name another:
  `cbrt` says `atan`, `pow` says `**`, `>>` and `>>>` name each other, `!=~` says `=~`, `stat` says `system`.
- In `tee`, `split` and redirects the same check makes mlr end in a deadlock, exit 2, once a few records follow.

## Decision

- **`MillerWriterSink` checks each record** once it is flattened or unflattened, and `MillerChain` holds the failure back to the end of the batch.
- **An error value holds its reason as text**, worded when the error is made, in `MillerError`. The text cannot change with a map it names.
- **Reasons are worded only in a run with `-x`**, through `MillerErrorReasons`, which belongs to the run as `MillerFloatOutputFormat` does.
  Without it every error stays the one shared `MillerValue.Error`: an ordinary run words nothing and holds on to nothing.
- **A function whose reason is not ported gives none**, and the line is `mlr: field c`, which mlr also prints for an error without a reason.
  A reason of snip's own would look like mlr's.
- **Records of `tee`, `split` and redirects are not checked** (BL-876).

## Consequences

- Arithmetic, bit, math, comparison, logical, `.` and cast functions, `system`, `exec` and `hostname`, indexing and slices of arrays have
  mlr's reasons. Strings, encodings and hashes (BL-872), collections and statistics (BL-873), times and number formats (BL-874), and failed
  commands and verbs (BL-875) follow.
- What a program writes to standard error after the failing record, in the same batch, comes before the data error. In mlr verbs and writer
  run side by side, so there it differs from run to run. So does which error wins when a later batch has a fatal one.
