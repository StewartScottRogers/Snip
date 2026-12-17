---
id: BL-195
title: Port Miller's math DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/MillerFunctionContext.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/IMillerRandomSource.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/MillerRandomSource.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/MillerFunctionContextTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/MillerRandomSourceTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-195 — Port Miller's math DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's math functions, each giving mlr 6.24.0's answer: abs acos acosh asin asinh atan atan2 atanh cbrt ceil cos cosh erf erfc exp expm1 floor invqnorm log log10 log1p logifit max min qnorm round roundm sgn sin sinh sqrt tan tanh urand urand32 urandelement urandint urandrange.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. Float formatting of results follows MillerNumberFormatter; urand* and urandint take an injected random source so tests are deterministic, and their range behaviour is pinned.

## Acceptance criteria

- [x] Every function this task names is registered and callable through the name table with Miller's arity.
- [x] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Math.

## Notes

- Widened `touches` to the context's root files: the urand* functions need a random-source seam (IMillerRandomSource, MillerRandomSource) on MillerFunctionContext, which had none. No task in Doing on origin/work/dark-factory named those files. The seam is a settable property with a default, so code that builds a context is unchanged.
- Plan (ADR-0097): Miller's own disposition vectors and matrices live in Math/MathDispositions (unary mudispo, atan2, min, max); roundm reuses `**`'s table, which is identical. erf, erfc, expm1 and log1p are ported from go1.24.0 src/math, and qnorm/invqnorm from Miller's pkg/lib/mlrmath.go; all match mlr bit for bit. GoConversions.ToInt64 keeps Go amd64's int64(NaN) = MinInt64 (roundm(7,0)). Source read from Miller v6.24.0 (BSD-2-Clause) and Go (BSD-3-Clause).
- Measured: 209 case rows plus branch rows, all with mlr 6.24.0 -n put 'end{print typeof(...), ...}'. The other unary functions call System.Math. Four measured rows differ from mlr by one ulp (atanh 0.5, cbrt -2, tan 1, acos 0.5). Porting Go's pure-Go trig, hyperbolic and cbrt functions is filed as BL-238, with those four rows as its acceptance; all other measured rows for those functions pass here.
- mlr's typeof(true) prints `bool`, but MillerValue.TypeName says `boolean`: filed as BL-237. MathCalls.Format writes `bool` until then.
- Platform: no test touches the file system, a path or a process. The System.Math-backed rows could differ by one ulp on glibc or macOS libm until BL-238 lands (ADR-0097).
- Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. dotnet build clean, fast tests green (Snip.Miller.Dsl.Functions.UnitTests: 972 passing).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f dce21d29.
- 2026-12-17: Doing -> Done. All 37 Miller math functions registered with Miller's arity and measured behaviour; erf, erfc, expm1 and log1p match mlr bit for bit
