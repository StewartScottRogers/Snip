# Snip.Jq.Builtins.Math.UnitLibrary

jq-1.8.2's math builtins (BL-217, ADR-0149). Part of the jq port behind `snip json`.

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
  same library. Do not port another libm algorithm for them unless it is measured to give jq's bits on every argument tried:
  jq's bits are its own library's. The Bessel functions on x86-64 Linux are such ports (`FdlibmBessel`, `FdlibmBesselAnyOrder`,
  ADR-0407), since a glibc compiled for x86-64-v3 gives other digits; `cbrt` has none. Exact ones are managed
  (`CFloatingPoint`, `FdlibmRemainder`, `CIntegerArguments` with x86-64's double-to-integer conversion in
  `CIntegerConversion`).
- Tests pin measured jq-1.8.2 answers. A row whose answer comes from the host's C library (`System.Math`'s
  transcendental functions or `CMathLibrary`) runs only where that answer holds, whatever `JqMathPlatform` it passes:
  `[OSCondition(OperatingSystems.Windows)]` for jq-windows-amd64's bits, `Windows | Linux` for jq-linux-amd64's bits
  that the Universal C Runtime also gives (kept on Windows for coverage). So does a row that depends on the processor
  (the sign of `infinite * 0`). Rows of managed functions, errors and exact integers run everywhere.
  `LinuxCMath` and `MacOSCMath` are excluded from coverage, which is measured on Windows.

- `jn` and `yn` of a high order take minutes: `JqAnyOrderLibmBuiltin` leaves them behind when the run is cancelled (ADR-0439).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
