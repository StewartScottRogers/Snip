# ADR-0276: stats2's principal components use Snip's own closed-form eigensolver

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Stewart that the solver is replaced (ADR-0270); how, by Claude under Stewart's delegation (BL-681)

## Context

`stats2 -a linreg-pca` needs the eigenvalues and eigenvectors of a 2x2 covariance matrix. `BivariateMath`
ported Miller's solver, which Miller marks "Loosely adapted from Numerical Recipes". ADR-0270 has it replaced
with code of Snip's own.

## Decision

- `SymmetricMatrixEigensolver` replaces it. It was written from the mathematics of the matrix [[a, b], [b, d]]:
  the eigenvalues are mean ± radius, with mean = (a + d) / 2 and radius = sqrt(((d - a) / 2)² + b²), and each
  eigenvector solves (a - e) x + b y = 0. The author did not open the solver it replaces, Miller's solver or
  Numerical Recipes. Two constants of the old class, a tolerance of 1e-12 and a limit of 20 iterations, were
  seen while its members were listed; the new solver uses neither.
- Against cancellation, the eigenvalue of larger magnitude is |mean| + radius with the mean's sign, and the
  other is the determinant divided by it, with b² corrected by a fused multiply-add. Against overflow and
  underflow, the matrix is first scaled by a power of two, which rounds nothing.
- These rules were measured from mlr 6.24.0's output and are kept:
  - The eigenvalue of larger magnitude comes first; on a tie, the one nearer to the second diagonal entry.
  - The eigenvector nearer to an axis has a positive component along it. When the diagonal entries are equal,
    a positive b gives (+, +) then (-, +), and a negative b gives (-, +) then (+, +).
  - An off-diagonal below 1e-6 in size counts as zero, whatever the size of the diagonal: 9.99999999e-7
    leaves the axes alone and 1e-6 turns them. The diagonal may then be infinite or NaN.
  - With a larger or NaN off-diagonal, an entry that is not finite stops the run with mlr's error, exit 1. The
    text is mlr's and names mlr's method, not Snip's.

## Measured

6,725 generated groups of points went through mlr 6.24.0 and the new solver with `-a covx,linreg-pca -v`:

| Result | Groups |
|---|---|
| The same bytes | 3,077 |
| Some last digits differ | 2,913 + 187 = 3,100 |
| mlr stops with its convergence error, snip answers | 548 |

The replaced solver gave mlr's bytes on all 6,177 groups mlr answers; it was not run on the other 548. No order or
sign differs. Where digits differ, the largest differences are:

- eigenvalues: 6.1e-16 of the greater eigenvalue;
- eigenvector components: 2.2e-16;
- quality: 5.6e-16;
- slope: 6.8e-16 of itself;
- intercept: mostly the last digits, but as it is a difference of two numbers, its relative difference grows when
  they nearly cancel. The largest was 1.7e-7 of an intercept of 1.3e-9.

## Consequences

- Last digits of `linreg-pca`, its `-v` fields and its `--fit` can differ from mlr's. They are not tuned: that
  would mean following mlr's algorithm.
- mlr refuses some finite data with a large variance; the smallest greater variance it refused here was 6.6e12.
  Whether it does depends on its own rounding, so snip answers all of them.
- Both are in `KnownDifferences.txt`. Unit tests keep mlr's measured text; the three cases whose last digits
  differ are compared to within 1e-15.
- The eigensolver is the only code in Snip found to come from Numerical Recipes. The search covered the book's
  name and its routine names in Snip's code and documents, and the comments of Miller's `mlrmath.go`.
