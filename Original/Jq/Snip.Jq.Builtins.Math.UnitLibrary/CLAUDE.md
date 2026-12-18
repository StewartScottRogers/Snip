# Snip.Jq.Builtins.Math.UnitLibrary

jq-1.8.2's math builtins (BL-217, ADR-0146). Part of the jq port behind `snip json`.

- `JqMathBuiltins.Register(catalogue[, JqMathPlatform])` adds every builtin: the libm functions of jq's
  src/libm.h, `abs`, `have_decnum` and `have_literal_numbers`. `infinite`, `nan`, `isinfinite`, `isnan`,
  `isnormal` and `tonumber` are Snip.Jq.Evaluator's core builtins, not here.
- `JqMathPlatform` is the jq build to follow: Windows lacks `exp10`, `gamma`, `significand`, `lgamma_r`, `drem`
  and `scalb` (each raises `Error: NAME/ARITY not found at build time`), stores exponent -1 for `frexp` of an
  infinity or NaN and has a 32-bit `long` for `scalbln`; Linux's `gamma` is `lgamma`, macOS's is `tgamma`.
- `Calling/`: builtin.c's macros. `JqUnaryLibmBuiltin` (`LIBM_DD`), `JqBinaryLibmBuiltin` (`LIBM_DDD`),
  `JqTernaryLibmBuiltin` (`LIBM_DDDD`), `JqPairLibmBuiltin` (`LIBM_DA`, an array of two), `JqMissingLibmBuiltin`
  (the `_NO` macros); `JqNumberArgument` raises `KIND (JSON) number required` with `JqValueDescription`'s
  30-byte cut.
- `Functions/`: one file per builtin, each naming its jq name and its C function.
- `Libm/`: the C functions. Transcendental ones call the platform C library jq links (`CMathLibrary`:
  `WindowsCMath` ucrtbase.dll, `LinuxCMath` libm.so.6, `MacOSCMath` libSystem) or `System.Math`, which calls the
  same library; never port a libm algorithm for them, since jq's bits are that library's. Exact ones are managed
  (`CFloatingPoint`, `FdlibmRemainder`, `CIntegerArguments` with x86-64's double-to-integer conversion in
  `CIntegerConversion`).
- Tests pin measured jq-1.8.2 answers. A value on which jq-windows-amd64 and jq-linux-amd64 disagree is pinned in an
  `[OSCondition(OperatingSystems.Windows)]` test only; cross-platform tests use arguments where both agree.
  `LinuxCMath` and `MacOSCMath` are excluded from coverage, which is measured on Windows.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
