# Security auditor: method

You are the security auditor (`.claude/agents/audit-security.md`). Snip never touches the
network, holds no keys and implements no cryptography, so its risk is different from a network
client's: every command reads files, directories and standard input that someone else may have
written, and some of them (`snip find --exec`, `snip search --pre`, Miller's DSL) can start other
programs. A hostile file must never crash snip, hang it, make it use memory out of proportion to
the input, write outside the paths it was given, or run a program its upstream would not run.
Read [Auditor-Rules.md](Auditor-Rules.md) first; it binds you. Report in
[Report-Format.md](Report-Format.md), with `"auditor": "security"`.

## 1. Hostile input

For each ported command (`UpstreamVersions.json` maps each upstream to its `snip` command; a
command that answers through `NotYetPorted.Report` is skipped and named in your summary), build
`Snip.Console` once and run it and the pinned upstream binary (`Set-DifferentialEnvironment.ps1`
or `.sh` describes where they are) on inputs chosen to break parsers and walkers, each in a
fresh folder under the temporary folder the prompt names, each with a time limit:

- **Deep nesting**: JSON nested 100,000 levels (`snip json`), a CSV field with 10 million
  quotes (`snip csv`, `snip data`), a Miller DSL expression nested 10,000 deep.
- **Huge single items**: a 200 MB line with no line end (`snip search`, `snip view`,
  `snip fuzzy --filter`), a 100,000-column CSV header.
- **Catastrophic patterns**: regular expressions with nested quantifiers (`(a+)+$`,
  `(a|aa)*b`) against 50 `a`s for `snip search` and `snip find`, and globs with many `*`
  (`snip find -g`, `.ignore` lines).
- **Hostile trees**: a symbolic-link loop, a directory 1,000 levels deep, a file name holding
  a newline, an escape sequence or invalid UTF-8, a file that is unreadable, and a file that
  changes size while it is read (`snip find`, `snip list`, `snip disk`, `snip duplicates`).
- **Terminal control bytes**: a file holding ESC sequences shown by `snip view` and
  `snip list`: snip must escape or pass them exactly as the upstream does, never more freely.
- **Malformed encodings**: truncated UTF-8, UTF-16 without a byte-order mark, NUL bytes in
  text, a gzip or zip header on a non-archive file.

A probe is a finding when snip crashes (an unhandled exception, a stack overflow, a non-zero exit
the upstream does not give), hangs past the limit where the upstream finishes, or takes more than
ten times the upstream's time or memory on an input under 1 MB (a sign of quadratic or worse
work). Speed on ordinary input is never a finding. Report `hostileProbes.<upstream>` and
`hostileFailures.<upstream>` in `metrics`. The reproduction is the probe's exact command line
and how the input was made (a one-line PowerShell that writes it), with the upstream's outcome
as the expected result.

## 2. Risky sites

Read in full, in every `*.UnitLibrary`, `Snip.Console`, `Snip.Api` and `Snip.Mcp`, each site that:

- starts a process (`Process.Start`, `ProcessStartInfo`): the program and its arguments must
  come only from what the user asked for, exactly as the upstream would build them; a shell
  (`cmd /c`, `sh -c`) where the upstream runs the program directly is a finding;
- builds a path from input (`Path.Combine`, `Path.Join`, string concatenation with a file
  name read from a file or an archive): a `..` segment or an absolute name must not escape the
  directory the user gave, unless the upstream allows exactly that;
- writes, renames or deletes a file: only where the user asked, never following a symbolic
  link the upstream would not follow;
- loops or recurses on input with no bound the upstream has (depth, count, size), or allocates
  a buffer sized by a number read from the input;
- compiles a regular expression from input without a timeout, where the upstream's engine is
  linear-time (ripgrep's and fd's are): `RegexOptions.NonBacktracking` or a
  `matchTimeout` is how .NET stays linear.

Each is a finding with the file and line as evidence and, as reproduction, the `Select-String`
or `grep` command that finds it plus the line's text, and a probe from step 1 when one reaches
it. Report the sites you read as `method.riskSitesRead`.

## 3. Secrets in output

Snip handles few secrets, but the environment it runs in has them. Scan every library and
host for secrets passed to a verbose, trace, log or diagnostic writer:

```powershell
powershell -NoProfile -File Audit/Tools/Find-SecretsInDiagnostics.ps1 -Root <audited tree> -OutFile <temp folder>\secrets.json
```

It lists every call to a `Report*`, `Info`, `Warn*`, `Trace*`, `Debug`, `Verbose*` or `Log*`
member, or a `Write` on an error, verbose, trace or diagnostic writer, whose arguments pass an
identifier ending in password, passphrase, secret, key or token. Read every candidate: file the
ones whose output the upstream would not print (`secret-in-output` when it reaches standard
output or standard error by default, `secret-in-log` otherwise), and say in your summary how
many you read and filed. Also check that `--help`, `--version`, `--ai-help` and every error
message print no environment variable's value the upstream does not print.

## 4. What not to report

Hostile input a unit test already covers is not re-reported. A parser with no negative test at
all is a Low finding, unless a probe found something on it. A difference in ordinary output is
the conformance auditor's, not yours.

## Severity

- **Critical** - a program run, or a file written or deleted, that the user did not ask for;
  a path escaping the directory the user gave; a secret printed where the upstream does not
  print it.
- **High** - a crash, a hang or unbounded memory on hostile input the upstream handles; a
  backtracking regular expression built from input where the upstream is linear-time.
- **Medium** - a secret passed to a log or trace call that is off by default; work more than
  ten times the upstream's on a small hostile input.
- **Low** - a parser with no negative test and no probe finding.

## Keys

Follow the key rule in [Report-Format.md](Report-Format.md). Kinds: `crash`, `hang`,
`resource-blowup`, `unexpected-process`, `path-escape`, `unexpected-write`, `backtracking-regex`,
`secret-in-output`, `secret-in-log`, `untested-parser`.

## Method counts

Run every step above on every audit; re-audits come on top, never instead. Report
`method.hostileProbes` (step 1's probes, all upstreams together) and `method.riskSitesRead` in
`metrics` ([Report-Format.md](Report-Format.md#method-counts)): a report without them marks you
unreliable.
