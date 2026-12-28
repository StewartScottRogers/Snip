using System.Text;

namespace Snip.Conformance.Jq;

/// <summary>
/// Runs <c>snip json</c> and the pinned jq-1.8.2 on the same fixture and standard input, one case per row of the
/// Options and Behaviour measured tables in Documentation/Product/Upstreams/Jq.md and per builtin family, and compares
/// exit code, standard output and standard error byte for byte.
/// </summary>
/// <remarks>
/// Both programs run on the same platform, so the Windows build's CR LF (and <c>-b</c>'s LF) is compared as it is, not
/// pinned. <c>JQ_COLORS</c> and <c>NO_COLOR</c> are removed and <c>HOME</c> names a directory that does not exist, so
/// the developer's own colours and <c>~/.jq</c> do not leak in. Where jq's answer comes from the platform's C library
/// and Snip's is pinned to another, the case runs only where the two agree: the math functions whose last digit differs
/// between jq-linux-amd64's static glibc and a newer running glibc run on Windows only (ADR-0149), and the date
/// builtins run everywhere with <c>LC_ALL=C</c>, the only locale whose names snip writes (ADR-0211), one local-time case
/// with <c>TZ</c> unset so both programs read the runner's own zone. A case where snip is known to differ is kept with
/// <c>[Ignore]</c> naming the task that fixes it.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class JqDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    // Inputs for the file options, a program file, a module library for -L, and a home with a ~/.jq library.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("in.json", "{\"a\":1,\"b\":[1,2,{\"c\":\"x\"}],\"d\":null}\n")
        .AddFile("two.json", "1 2\n")
        .AddFile("bad.json", "1 {\n")
        .AddFile("raw.txt", "line1\nline2\n")
        // Longer than the 4091 bytes jq reads at once: values early in a line, a CR LF and a two-byte character across
        // that boundary.
        .AddFile("longline.json", "1" + new string(' ', 9000) + "\n2\n")
        .AddFile("longstrings.json", "\"" + new string('a', 4089) + "\"\r\n\"" + new string('b', 4089) + "\u00e9" + new string('b', 4090) + "\"\r\n\"c\"\r\n")
        .AddFile("prog.jq", ".a\n")
        .AddFile("sub/origin.jq", "get_prog_origin\n")
        .AddFile("lib/a.jq", "def f: \"from a\";\n")
        .AddFile("lib/b.jq", "module {name: \"b\", version: 1};\nimport \"a\" as a;\ndef g: a::f + \"!\";\n")
        .AddFile("lib/d.json", "{\"k\":1}\n")
        .AddFile("lib/broken.jq", "def f: ;\n")
        .AddFile("home/.jq", "def hello: \"hi\";\n")
        .AddDirectory("adir");

    private static readonly Dictionary<string, string?> NeutralEnvironment = new()
    {
        ["JQ_COLORS"] = null,
        ["NO_COLOR"] = null,
        ["HOME"] = "nohome",
    };

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("")]
    [DataRow("{\"a\":1}")]
    [DataRow("{\"a\":1}", ".")]
    [DataRow("{\"a\":1}", "-c", ".")]
    [DataRow("100000000000000000001 1.000 1e1000 0.1", "-c", ".")]
    [DataRow("100000000000000000001 1.000 1e1000 0.1", "-c", ".+0")]
    [DataRow("\"x\\ty\" 1", "-r", ".")]
    [DataRow("\"a\" \"b\" 1", "-j", ".")]
    [DataRow("\"a\" \"b\" 1", "--raw-output0", ".")]
    [DataRow("{\"b\":1,\"a\":{\"d\":2,\"c\":3}}", "-S", "-c", ".")]
    [DataRow("{\"a\":[1,{\"b\":2}]}", "--tab", ".")]
    [DataRow("{\"a\":[1,{\"b\":2}]}", "--indent", "0", ".")]
    [DataRow("{\"a\":[1,{\"b\":2}]}", "--indent", "1", ".")]
    [DataRow("{\"a\":[1,{\"b\":2}]}", "--indent", "7", ".")]
    [DataRow("{\"a\":[null,false,true,1,\"s\",{}]}", "-C", "-c", ".")]
    [DataRow("{\"a\":[null,false,true,1,\"s\",{}]}", "-C", ".")]
    [DataRow("{\"a\":1}", "-M", ".")]
    [DataRow("{\"a\":[1,2]}", "--stream", "-c", ".")]
    [DataRow("[1,", "--stream-errors", "-c", ".")]
    [DataRow("1", "--seq", ".")]
    [DataRow("\u001e1\n\u001e[2]\n", "--seq", "-c", ".")]
    [DataRow("1 2", "-s", "-c", ".")]
    [DataRow("a\nb\n", "-R", ".")]
    [DataRow("a\nb\n", "-Rs", ".")]
    [DataRow("a\nb\n", "-Rn", "-c", "[inputs]")]
    [DataRow("", "-n", "1, 2")]
    [DataRow("{\"a\":1}", "--unbuffered", "-c", ".")]
    [DataRow("\"x\"", "-abcSjMr", ".")]
    [DataRow("", "-n", "-a", "\"\\u00e9\\ud83d\\ude00\"")]
    [DataRow("", "-n", "-b", "1, \"a\"")]
    [DataRow("", "-n", "--binary", "-c", "[1]")]
    [DataRow("1 2 3", "-n", "-c", "[inputs]")]
    [DataRow("1 2 3", "-n", "input")]
    [DataRow("", "-n", "-c", "[1,2] | .[5], $__loc__")]
    [DataRow("1", "-c", "input_filename")]
    public async Task Options_MatchesJq(string input, params string[] arguments) =>
        await AssertMatchesJqAsync(input, arguments);

    [TestMethod]
    [DataRow("--version")]
    [DataRow("-V")]
    [DataRow("--help")]
    [DataRow("-h")]
    public async Task Meta_PrintsVersionOrHelp_MatchesJq(string option) =>
        await AssertMatchesJqAsync(string.Empty, option);

    [TestMethod]
    [DataRow("-n", "--arg", "x", "1", "$x")]
    [DataRow("-n", "-c", "--argjson", "x", "{\"a\":[1]}", "$x")]
    [DataRow("-n", "-c", "--slurpfile", "x", "two.json", "$x")]
    [DataRow("-n", "--rawfile", "x", "raw.txt", "$x")]
    [DataRow("-n", "-c", "--args", "$ARGS", "a", "b")]
    [DataRow("-n", "-c", "--jsonargs", "$ARGS", "1", "{\"a\":2}")]
    [DataRow("-n", "-c", "--arg", "x", "1", "--argjson", "y", "2", "$ARGS")]
    [DataRow("-n", "-c", "$__prog_args", "--args", "a")]
    [DataRow("-c", ".", "in.json")]
    [DataRow("-c", ".", "in.json", "two.json")]
    [DataRow("-c", "input_filename", "in.json", "two.json")]
    [DataRow("-f", "prog.jq", "in.json")]
    [DataRow("--from-file", "prog.jq", "in.json")]
    [DataRow("in.json", "-f", "prog.jq")]
    [DataRow("-n", "--", "1")]
    [DataRow("-c", "-s", ".", "two.json", "two.json")]
    [DataRow("-c", "-n", "[inputs]", "two.json", "in.json")]
    [DataRow("-c", "input_line_number", "longline.json")]
    [DataRow("-c", ".a", "longline.json")]
    [DataRow("-c", "[input_line_number, length]", "longstrings.json")]
    [DataRow("-c", "-R", "[input_line_number, length]", "longstrings.json")]
    [DataRow("-c", "-n", "--stream", "[inputs | input_line_number]", "longstrings.json")]
    public async Task ArgumentsAndFiles_MatchesJq(params string[] arguments) =>
        await AssertMatchesJqAsync(string.Empty, arguments);

    [TestMethod]
    [DataRow("false", "-e", ".")]
    [DataRow("null", "-e", ".")]
    [DataRow("1", "-e", ".")]
    [DataRow("1", "-e", "empty")]
    [DataRow("", "-e", ".")]
    [DataRow("", "-e", "-n", "null, 1")]
    [DataRow("", "-e", "-n", "1, null")]
    [DataRow("", "--exit-status", "-n", "false")]
    [DataRow("1 {", "-c", ".")]
    [DataRow("nul", ".")]
    [DataRow("[1,]", ".")]
    [DataRow("{\"a\":1 \"b\":2}", ".")]
    [DataRow("1 \"a\" 2", ".+1")]
    [DataRow("1", "error(\"x\")")]
    [DataRow("1", "error({\"a\":1})")]
    [DataRow("1", "error(null)")]
    [DataRow("1", "error")]
    [DataRow("1", "halt_error")]
    [DataRow("\"bye\\n\"", "halt_error")]
    [DataRow("{\"a\":1}", "halt_error")]
    [DataRow("\"x\"", "halt_error(7)")]
    [DataRow("1", "halt_error(0)")]
    [DataRow("1", "halt")]
    [DataRow("1 2", "halt")]
    [DataRow("", "-n", "input")]
    public async Task ExitStatus_MatchesJq(string input, params string[] arguments) =>
        await AssertMatchesJqAsync(input, arguments);

    [TestMethod]
    [DataRow("1", "halt_error(-3)")]
    [DataRow("1", "halt_error(300)")]
    [DataRow("1", "-e", "halt_error")]
    [DataRow("1", "-e", "halt_error(0)")]
    [DataRow("1", "-e", "halt_error(3)")]
    [DataRow("1", "-e", "halt_error(-3)")]
    [DataRow("1", "-e", "halt_error(-1.7)")]
    [DataRow("1", "-e", "halt_error(-300)")]
    [DataRow("", "-e", "-n", "null, halt_error(-4)")]
    [DataRow("1 2 3", "-e", "if . == 2 then halt_error(-4) else . end")]
    [DataRow("1 2 3", "-e", "if . == 2 then halt_error(-4) else null end")]
    public async Task HaltErrorCode_MatchesJq(string input, params string[] arguments) =>
        await AssertMatchesJqAsync(input, arguments);

    // C leaves the conversion of a number no int holds undefined: snip gives x64's answer, and macOS runs on arm64.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow("halt_error(1e10)")]
    [DataRow("-e", "halt_error(1e10)")]
    [DataRow("-e", "halt_error(nan)")]
    public async Task HaltErrorCodeOutOfRange_MatchesJq(params string[] arguments) =>
        await AssertMatchesJqAsync("1", arguments);

    [TestMethod]
    [DataRow(".+")]
    [DataRow("foo")]
    [DataRow("foo | bar")]
    [DataRow("1 +")]
    [DataRow("[1,2")]
    [DataRow("{a:}")]
    [DataRow("\"\\x\"")]
    [DataRow("1/0")]
    [DataRow("$x")]
    [DataRow("break $x")]
    [DataRow("def f: f(1); f")]
    [DataRow("date")]
    [DataRow("dateadd(\"seconds\"; 1)")]
    [DataRow("if 1 then 2")]
    [DataRow(".a.[")]
    [DataRow("reduce . as $x (0)")]
    public async Task CompileError_ExitsThree_MatchesJq(string program) =>
        await AssertMatchesJqAsync("1", "-n", program);

    [TestMethod]
    [DataRow("--bogus", ".")]
    [DataRow("-z", ".")]
    [DataRow("--indent", "8", ".")]
    [DataRow("--indent", "-2", ".")]
    [DataRow("--indent")]
    [DataRow("--arg", "x")]
    [DataRow("--argjson", "x", "{", ".")]
    [DataRow("--argjson", "x")]
    [DataRow("-n", "--jsonargs", "$ARGS", "1", "{")]
    [DataRow("--slurpfile", "x", "nofile", ".")]
    [DataRow("--slurpfile", "x", "bad.json", ".")]
    [DataRow("--rawfile", "x", "nofile", ".")]
    [DataRow("--rawfile", "x")]
    [DataRow("-L")]
    [DataRow("-f", "nofile")]
    [DataRow("-f")]
    [DataRow(".", "missing.json")]
    [DataRow("-c", ".", "in.json", "missing.json", "two.json")]
    [DataRow("-c", ".", "bad.json", "two.json")]
    public async Task UsageAndFileError_MatchesJq(params string[] arguments) =>
        await AssertMatchesJqAsync(string.Empty, arguments);

    // A directory as an input file: jq-windows reads it as Permission denied; Linux and macOS were not measured (BL-221).
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task DirectoryAsInputFile_IsReported_MatchesJq() =>
        await AssertMatchesJqAsync(string.Empty, ".", "adir");

    [TestMethod]
    [DataRow("{} + 1")]
    [DataRow("[] | .[\"a\"]")]
    [DataRow("{} | .[0]")]
    [DataRow("\"a\" | tonumber")]
    [DataRow("1 | keys")]
    [DataRow("[1] - 1")]
    [DataRow("{} | implode")]
    [DataRow("[1114112] | implode")]
    [DataRow("\"a\" * -1")]
    [DataRow("1 as [$a] | $a")]
    [DataRow("null | test(\"a\")")]
    [DataRow("\"a\" | test(\"(\")")]
    [DataRow("{} | @csv")]
    [DataRow("[{}] | @tsv")]
    [DataRow("{} | @sh")]
    [DataRow("\"a\" | fromjson")]
    [DataRow("1 | ltrimstr(1) | error")]
    [DataRow("[1,2] | setpath([\"a\"]; 1)")]
    [DataRow("{} | tostream | fromstream(.)")]
    [DataRow("try error(\"x\") catch . | error")]
    [DataRow("limit(-1; 1, 2)")]
    [DataRow("\"x\" | splits(1)")]
    [DataRow("\"x\" | .a.b?")]
    [DataRow("null | .[error(\"x\")]?")]
    [DataRow("[1] | . |= (. as [$a] ?// $a | $a)")]
    public async Task RuntimeError_ExitsFive_MatchesJq(string program) =>
        await AssertMatchesJqAsync(string.Empty, "-n", "-c", program);

    [TestMethod]
    [DataRow("1, \"a\", [1], {\"a\":1}, null | type")]
    [DataRow("[.[] | . + 1]")]
    [DataRow("{\"a\":1} + {\"b\":2} * {\"b\":{\"c\":3}}")]
    [DataRow("[1,2,3] - [2], \"ab\" * 3, \"a,b\" / \",\", 7 % 3, -7 % 3, 5 / 2")]
    [DataRow("[3,1,2] | sort, reverse, min, max, add, length, unique")]
    [DataRow("[null, true, false, 0, \"a\", [], {}] | sort")]
    [DataRow("[{\"a\":2,\"b\":1},{\"a\":1,\"b\":2},{\"a\":2,\"b\":0}] | sort_by(.a), group_by(.a), unique_by(.a), min_by(.b), max_by(.b)")]
    [DataRow("{\"a\":1,\"b\":2} | keys, keys_unsorted, to_entries, with_entries(.value += 1), length, has(\"a\")")]
    [DataRow("[[\"a\",1],[\"b\",2]] | map({key: .[0], value: .[1]}) | from_entries")]
    [DataRow("[1,[2,[3]]] | flatten, flatten(1), add")]
    [DataRow("[range(5)], [range(2; 10; 3)], [range(5; 0; -2)]")]
    [DataRow("[limit(3; range(10))], first(range(10)), [first, last, nth(1)] , [skip(2; 1, 2, 3)]")]
    [DataRow("[1,2,3] | first, last, nth(1), any(. > 2), all(. > 0), contains([1]), inside([1,2,3,4]), indices(2), index(2), rindex(2)")]
    [DataRow("reduce range(5) as $x (0; . + $x), [foreach range(5) as $x (0; . + $x)], [foreach range(5) as $x (0; . + $x; [$x, .])]")]
    [DataRow("[label $out | range(10) | if . > 2 then break $out else . end]")]
    [DataRow("[.[]?], (try error(\"x\") catch .), (1 as $x | 2 as $y | [$x, $y]), ({\"a\":1} as {a: $v} | $v)")]
    [DataRow("[[1,2]] | .[] as [$a, $b] | {a: $a, b: $b}")]
    [DataRow("[[1], {\"a\":2}] | .[] as [$a] ?// {a: $a} | $a")]
    [DataRow("[1] | (. as [$a] ?// $a | $a) | if . == 1 then error(\"x\") else . end")]
    [DataRow("[1] | path(. as [$a] ?// $a | .), first(. as [$a] ?// $a | $a)")]
    [DataRow("[1] | reduce (. as [$a] ?// $a | $a) as $x (0; if $x == 1 then error(\"x\") else [., $x] end)")]
    [DataRow("[foreach (1, 2) as $x (0; if $x == 1 then empty else [., $x] end)]")]
    [DataRow("[until(. > 100; . * 2)], [1 | limit(5; repeat(. * 2))], [1 | while(. < 50; . * 3)], [10 | recurse(if . > 0 then . - 3 else empty end)]")]
    [DataRow("def f(x): x * 2; def g($a; $b): $a + $b; f(3), g(1; 2), ([1,2] | map(f(.)))")]
    [DataRow("def fac: if . <= 1 then 1 else . * (. - 1 | fac) end; 10 | fac")]
    [DataRow("{\"a\":[1,{\"b\":2}]} | [paths], [leaf_paths], [paths(type == \"number\")], getpath([\"a\",1,\"b\"]), [tostream]")]
    [DataRow("{\"a\":[1,{\"b\":2}]} | setpath([\"a\",0]; 9), delpaths([[\"a\",1]]), del(.a[0]), to_entries, pick(.a[1].b)")]
    [DataRow("{\"a\":[1,{\"b\":2}]} | .a[1].b |= . + 1, .a[0] += 10, .c //= 5, (.. |= (numbers |= . * 2))")]
    [DataRow("{\"a\":[1,{\"b\":2}]} | walk(if type == \"number\" then . + 1 else . end), [.. | numbers], fromstream(tostream)")]
    [DataRow("[1,[2]] | [truncate_stream(1; tostream)], (tojson | fromjson), tostring, @json, @text")]
    [DataRow("[1,null,2] | map(values), map(. // 0), [.[] | select(. != null)], [.[] | numbers], (.[1] |= empty)")]
    [DataRow("[[1,2],[3,4]] | transpose, combinations | tostring")]
    [DataRow("{\"a\":{\"b\":1}} | [splits(\"x\")?], getpath([\"a\",\"b\"]), [getpath([\"x\",\"y\"])], has(\"a\"), (.a | in({\"b\":2}) | not)")]
    [DataRow("$ENV.HOME, env.HOME, ($ENV | type), (env | type), input_line_number, ([builtins | length > 100])")]
    [DataRow("[1, 1.0, 1.10, 100000000000000000001, 1e1000, 0.1] | ., map(. + 0), tojson, (.[2] | tostring)")]
    [DataRow("[infinite, -infinite, nan] | ., map(isinfinite), map(isnan), map(isnormal), (nan < 1), ([nan, 1] | sort)")]
    [DataRow("[1, \"1\", [1]] | map(tostring), map(tojson), (.[1] | tonumber), toarray, ([.[] | toarray])")]
    [DataRow("[1,2] | getpath([5]), .[1:], .[:-1], .[-1], (.[1:] = [\"x\"]), (\"abcdef\" | .[2:4])")]
    [DataRow("{\"a\":1} | debug, debug(\"msg\"), (\"to stderr\" | stderr), 2")]
    [DataRow("[1,2,3] | add(.[] * 2), (\"abc\" | ascii), have_decnum, have_literal_numbers, ([1, -2.5, null] | map(abs?))")]
    [DataRow("getpath([\"a\"]) as $x | $x, ([paths] | length), (null | [.[]?]), ({} | .a.b.c), (null | .[1:2])")]
    [DataRow("{\"a\":1,\"b\":null} | [.[] | . as $v | $v], (to_entries | map(select(.value)) | from_entries), del(.b), ({} | .a += 1)")]
    [DataRow("input_filename, $__loc__, ([limit(0; 1, 2)]), (try (1, error(\"x\"), 3) catch \"caught\")")]
    public async Task CoreBuiltins_MatchesJq(string program) =>
        await AssertMatchesJqAsync("[1,2,3]", "-c", program);

    // jq keeps a literal's digits under negation and reads the program literal -0 as +0.
    [TestMethod]
    public async Task NegatedNumberLiterals_KeepTheirDigits_MatchesJq() =>
        await AssertMatchesJqAsync("[1, 1.0, 1.10, 100000000000000000001, 1e1000]", "-c", "., map(-.), [-0, -1.10, -1e1000]");

    [TestMethod]
    [DataRow("\"Hello, World\" | ascii_downcase, ascii_upcase, length, utf8bytelength, explode, (explode | implode)")]
    [DataRow("\"  pad  \" | trim, ltrim, rtrim, ltrimstr(\"  \"), rtrimstr(\"  \"), (\"xabx\" | trimstr(\"x\"))")]
    [DataRow("\"a,b, c\" | split(\",\"), split(\", *\"; null), [splits(\", *\")], (split(\",\") | join(\"-\")), startswith(\"a\"), endswith(\"c\")")]
    [DataRow("\"é😀\" | length, utf8bytelength, explode, @base64, (@base64 | @base64d), @uri, (@uri | @urid), @base32, (@base32 | @base32d)")]
    [DataRow("[1, \"a\\\"b\", null, true, 1.5] | @csv, @tsv, @sh, @html, @json, @text")]
    [DataRow("\"<&'\\\">\" | @html, @sh, @uri, (\"x\" | @sh \"echo \\(.)\"), @json \"v=\\(.)\"")]
    [DataRow("\"test 123 abc 45\" | test(\"\\\\d+\"), [match(\"\\\\d+\"; \"g\") | .string], [scan(\"\\\\d+\")], [scan(\"(\\\\w)(\\\\d)\")]")]
    [DataRow("\"foo bar FOO\" | test(\"foo\"; \"i\"), [match(\"FOO\"; \"gi\") | .offset], sub(\"o\"; \"0\"), gsub(\"o\"; \"0\"), gsub(\"(?<x>[a-z]+)\"; \"<\\(.x)>\")")]
    [DataRow("\"xyz\" | capture(\"(?<first>.)(?<rest>.*)\"), [match(\"\"; \"g\") | .offset], gsub(\"\"; \"-\"), sub(\"(?<a>y)\"; \"\\(.a)\\(.a)\"; \"g\")")]
    [DataRow("\"aXbXc\" | [match(\"x\"; \"gi\")], splits(\"x\"; \"i\"), ascii_downcase, (. / \"X\"), ([.] | implode?)")]
    [DataRow("\"a1b22c333\" | [scan(\"[0-9]+\"; \"g\")], (capture(\"(?<n>[0-9]+)\"; \"g\")), [match(\"(a)|(z)\").captures[] | .string]")]
    [DataRow("\"tab\\there\" | @text, @json, ., tojson, ([.] | @tsv), ltrimstr(\"tab\"), (.[2:] | ascii_upcase)")]
    [DataRow("\"1.5\", \"1e3\", \"-0\", \"nan\", \" 1\" | try tonumber catch \"bad\"")]
    [DataRow("\"abc\" | indices(\"b\"), index(\"c\"), rindex(\"a\"), contains(\"bc\"), inside(\"xabcx\"), (\"a-b-c\" | indices(\"-\"))")]
    [DataRow("\"x\\(1 + 2)y\", \"\\([1,2])\", @base64 \"\\(\"hi\")\", (\"aé\" | @uri), (\"%41%zz\" | try @urid catch .)")]
    public async Task StringAndRegexBuiltins_MatchesJq(string program) =>
        await AssertMatchesJqAsync(string.Empty, "-n", "-c", program);

    [TestMethod]
    [DataRow("[1.5, -1.5, 2.5, -0.5] | map(floor), map(ceil), map(round), map(trunc), map(fabs), map(rint), map(nearbyint)")]
    [DataRow("[0, 1, 4, 2] | map(sqrt), map(exp2), map(pow(.; 2)), map(log2), map(exp), map(log), map(log10)")]
    [DataRow("[0, 0.5, 1] | map(sin), map(cos), map(tan), map(asin), map(acos), map(atan), map(sinh), map(cosh), map(tanh)")]
    [DataRow("pow(2; 10), pow(2; 0.5), atan2(1; 1), fmod(7; 3), fmin(1; 2), fmax(1; 2), fdim(5; 3), copysign(3; -1), hypot(3; 4)")]
    [DataRow("ldexp(3; 2), scalb(3; 2)?, scalbln(3; 2), nearbyint(2.5), logb(8), (8 | frexp), (3.5 | modf), significand?, gamma?")]
    [DataRow("[1, 2, 3] | map(expm1), map(log1p), map(j0), map(j1), map(y0), map(y1), (jn(1; 2)), (yn(1; 2))")]
    [DataRow("[0.3, 0.7, 1.1, 1.9, 2.5, 3.3, 5, 11, 40, 1000] | map(j0), map(j1), map(y0), map(y1), (.[] as $x | [jn(2, 3, 7, -3; $x), yn(2, 3, 7, -3; $x)])")]
    [DataRow("fma(2; 3; 4), nextafter(1; 2), nexttoward(1; 0), remainder(7; 4), drem(7; 4)?, (5 | exp10)?, ldexp(1; 1024), (infinite | floor)")]
    [DataRow("[infinite, -infinite, nan] | map(frexp), map(sqrt), map(floor | isnan)")]
    [DataRow("1e308 * 10, -1e308 * 10, (0 | log), (-1 | sqrt | isnan), (1 / 3), (2 / 3 * 3), 0.1 + 0.2, 1e-7, 123456789012, 1.5e300 * 1.5e10")]
    public async Task MathBuiltins_ValuesThePlatformsAgreeOn_MatchesJq(string program) =>
        await AssertMatchesJqAsync(string.Empty, "-n", "-c", program);

    // Newer glibc (2.41 on) rounds these correctly where jq-linux-amd64's static glibc does not (ADR-0149).
    // cbrt depends on how glibc was compiled: Ubuntu's amd64v3 build, which GitHub's Linux runner has, gives another last digit (ADR-0407).
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[1, 2, 3] | map(cbrt)")]
    [DataRow("[0.5, 1, 2] | map(erf), map(erfc), map(asinh), map(tgamma)")]
    [DataRow("[1.5, 2, 10] | map(acosh), ([0.5, -0.5] | map(atanh))")]
    public async Task MathBuiltins_GlibcVersionDependent_MatchesJqOnWindows(string program) =>
        await AssertMatchesJqAsync(string.Empty, "-n", "-c", program);

    [TestMethod]
    [DataRow("1425599621 | todate, gmtime, (gmtime | mktime), (gmtime | todate), todateiso8601")]
    [DataRow("\"2015-03-05T23:51:47Z\" | fromdate, fromdateiso8601, strptime(\"%Y-%m-%dT%H:%M:%SZ\"), (strptime(\"%Y-%m-%dT%H:%M:%SZ\") | mktime)")]
    [DataRow("1425599621 | strftime(\"%Y-%m-%d %H:%M:%S %a %b %j %u %w %y %e %p %%\"), strftime(\"%A, %B %d, %Y\"), strftime(\"%c|%x|%X|%r|%D|%T|%R\")")]
    [DataRow("1425599621 | gmtime | strftime(\"%G-W%V-%u %U %W %I %C %h %n%t\"), (.[0] += 1 | mktime), (.[1] += 13 | mktime | todate)")]
    [DataRow("-43200, 0, 32536850399 | todate")]
    [DataRow("1e20 | try todate catch .")]
    [DataRow("\"10:30 PM, Jan 5 2020\" | strptime(\"%H:%M %p, %b %d %Y\"), (\"x\" | try strptime(\"%Y\") catch .)")]
    [DataRow("1425599621 | try strftime(\"%k\") catch ., (try (\"a\" | gmtime) catch .), (try ([] | mktime) catch .), (try (1 | strftime(1)) catch .)")]
    [DataRow("now | type, (now > 1700000000)")]
    public async Task DateBuiltins_InUniversalTime_MatchesJq(string program) =>
        await AssertMatchesJqAsync(new JqRun { Environment = { ["LC_ALL"] = "C" } }, "-n", "-c", program);

    // %x is the one date conversion Apple's en_US.UTF-8 writes and reads differently from C (ADR-0211).
    [TestMethod]
    [OSCondition(OperatingSystems.OSX)]
    [DataRow("1425599621 | strftime(\"%x|%Ex|%c|%X|%r|%D|%a %A %b %B %p\")")]
    [DataRow("\"03/05/2015\", \"03/05/15\" | strptime(\"%x\"), strptime(\"%Ex\")")]
    public async Task DateBuiltins_InUnitedStatesEnglish_MatchesJqOnMacOS(string program) =>
        await AssertMatchesJqAsync(new JqRun { Environment = { ["TZ"] = "UTC", ["LC_ALL"] = "en_US.UTF-8" } }, "-n", "-c", program);

    // The machine's own zone, as both programs read it with TZ unset: the case compares whatever zone the runner has.
    [TestMethod]
    public async Task DateBuiltins_InTheLocalZone_MatchesJq() =>
        await AssertMatchesJqAsync(
            new JqRun { Environment = { ["TZ"] = null, ["LC_ALL"] = "C" } },
            "-n",
            "-c",
            "1425599621, 1436000000 | localtime, strflocaltime(\"%H %Z %z\"), (localtime | mktime), (gmtime | strftime(\"%z %Z\")), (localtime | todate)");

    [TestMethod]
    [OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
    [DataRow("America/New_York")]
    [DataRow("Asia/Kolkata")]
    [DataRow("UTC")]
    public async Task DateBuiltins_InTheZoneTzNames_MatchesJqOnLinuxAndMacOS(string zone) =>
        await AssertMatchesJqAsync(
            new JqRun { Environment = { ["TZ"] = zone, ["LC_ALL"] = "C" } },
            "-n",
            "-c",
            "(1425599621, 1436000000 | localtime, strflocaltime(\"%c %z %Z %s\"), strftime(\"%c %z %Z %s\")), ([2015,2,8,2,30,0], [2015,10,1,1,30,0] | strflocaltime(\"%F %T %Z %s\")), (\"2015-03-05 7:05 PM\" | strptime(\"%F %I:%M %p\"))");

    // Times before a zone's first change and after its last, and TZ read as a string (ADR-0525). The times are after
    // 1900, the first year macOS's mktime takes, and the instant before it shows what both then write.
    [TestMethod]
    [OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
    [DataRow("America/New_York")]
    [DataRow("Europe/Dublin")]
    [DataRow("Africa/Monrovia")]
    [DataRow(":Asia/Kolkata")]
    [DataRow("IST-5:30")]
    [DataRow("EST5EDT,M3.2.0,M11.1.0")]
    [DataRow("AAA-10BBB,M10.1.0,M4.1.0/3")]
    [DataRow("Bogus/Zone")]
    [DataRow("")]
    public async Task DateBuiltins_OfZoneFilesAndTzStrings_MatchesJqOnLinuxAndMacOS(string zone) =>
        await AssertMatchesJqAsync(
            new JqRun { Environment = { ["TZ"] = zone, ["LC_ALL"] = "C" } },
            "-n",
            "-c",
            "-3000000000, -1500000000, 0, 1425599621, 1440000000, 4000000000 | localtime, strflocaltime(\"%F %T %z %Z %s\")");

    // The corners of Apple's mktime that JqAppleMktimeCornerTests pins (ADR-0211), in real zones. New York's clocks
    // skipped an hour for daylight saving time in 1960 too; Pyongyang's and Caracas's skipped half an hour when their
    // standard offset changed.
    [TestMethod]
    [OSCondition(OperatingSystems.OSX)]
    [DataRow("America/New_York", "[2015,2,8,2,59,60]")]
    [DataRow("America/New_York", "[2015,2,8,2,0,-1]")]
    [DataRow("America/New_York", "[2015,2,8,2,30,60]")]
    [DataRow("America/New_York", "[1960,3,24,2,30,0]")]
    [DataRow("Asia/Pyongyang", "[2018,4,4,23,45,0]")]
    [DataRow("America/Caracas", "[2016,4,1,2,45,0]")]
    public async Task DateBuiltins_OfTimesClocksSkip_MatchesJqOnMacOS(string zone, string time) =>
        await AssertMatchesJqAsync(
            new JqRun { Environment = { ["TZ"] = zone, ["LC_ALL"] = "C" } },
            "-n",
            "-c",
            $"{time} | strflocaltime(\"%F %T %Z %s\")");

    // The C runtime of jq's Windows build reads TZ by rules of its own and refuses no value (ADR-0230).
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("EST5EDT")]
    [DataRow("IST-5:30")]
    [DataRow("AAA-3:15:30BBB")]
    [DataRow("America/New_York")]
    [DataRow("EST5EDT,M3.2.0,M11.1.0")]
    [DataRow("XXX100YYY")]
    [DataRow("")]
    public async Task DateBuiltins_InTheZoneTzNames_MatchesJqOnWindows(string zone) =>
        await AssertMatchesJqAsync(
            new JqRun { Environment = { ["TZ"] = zone } },
            "-n",
            "-c",
            "(1425599621, 1436000000 | localtime, strflocaltime(\"%H %Z %z\"), strftime(\"%Z %z\"), (localtime | mktime)), ([2015,2,8,2,30,0], [2015,10,1,1,30,0], [1960,0,1,0,0,0] | . + [0,0] | strflocaltime(\"%c %Z %z\"))");

    [TestMethod]
    public async Task Modules_ImportFromTheLibraryPath_MatchesJq() =>
        await AssertMatchesJqAsync(string.Empty, "-n", "-L", "lib", "import \"a\" as a; a::f");

    [TestMethod]
    public async Task Modules_NotFound_ExitsThree_MatchesJq() =>
        await AssertMatchesJqAsync(string.Empty, "-n", "import \"x\" as x; 1");

    [TestMethod]
    [DataRow("-Llib", "-n", "-c", "include \"a\"; f")]
    [DataRow("--library-path", "lib", "-n", "-c", "import \"b\" as b; b::g")]
    [DataRow("-L", "lib", "-n", "-c", "import \"d\" as $d; $d, $d::d")]
    [DataRow("-L", "lib", "-n", "-c", "\"b\" | modulemeta")]
    [DataRow("-L", "lib", "-n", "-c", "import \"nosuch\" as x; 1")]
    [DataRow("-L", "lib", "-n", "-c", "import \"a\" as a; a::nosuch")]
    [DataRow("-n", "-c", "include \"lib/a\"; f")]
    public async Task Modules_MatchesJq(params string[] arguments) =>
        await AssertMatchesJqAsync(string.Empty, arguments);

    // These print the fixture's absolute path through jq_realpath. On macOS the temporary directory sits under the
    // /var symbolic link, and how both resolve it was not measured (BL-221), so they run on Windows and Linux only.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow("-L", "lib", "-n", "-c", "get_search_list")]
    [DataRow("-L", "lib", "-n", "-c", "import \"broken\" as x; 1")]
    [DataRow("-n", "-r", "get_prog_origin")]
    [DataRow("-n", "-r", "-f", "sub/origin.jq")]
    public async Task Modules_PrintTheRealPath_MatchesJq(params string[] arguments) =>
        await AssertMatchesJqAsync(string.Empty, arguments);

    [TestMethod]
    public async Task HomeJq_IsLoadedAsALibrary_MatchesJq() =>
        await AssertMatchesJqAsync(new JqRun { Environment = { ["HOME"] = "home" } }, "-n", "hello");

    [TestMethod]
    [DataRow("0;31")]
    [DataRow("0;31:0;32:0;33:0;34:0;35:0;36:0;37:1;31")]
    [DataRow("bogus")]
    public async Task JqColors_PaintTheOutput_MatchesJq(string colors) =>
        await AssertMatchesJqAsync(
            new JqRun { StandardInput = "{\"a\":[null,false,true,1,\"s\"]}", Environment = { ["JQ_COLORS"] = colors } },
            "-C",
            "-c",
            ".");

    [TestMethod]
    public async Task Environment_IsReadByEnvAndDollarEnv_MatchesJq() =>
        await AssertMatchesJqAsync(new JqRun { Environment = { ["SNIP_JQ_PROBE"] = "probe value" } }, "-n", "-c", "$ENV.SNIP_JQ_PROBE, env.SNIP_JQ_PROBE");

    private Task AssertMatchesJqAsync(string standardInput, params string[] arguments) =>
        AssertMatchesJqAsync(new JqRun { StandardInput = standardInput }, arguments);

    private async Task AssertMatchesJqAsync(JqRun run, params string[] arguments)
    {
        string? jq = UpstreamEnvironment.Find("jq", Environment.GetEnvironmentVariable);
        if (jq is null)
        {
            Assert.Inconclusive($"jq is not installed: set {UpstreamEnvironment.VariableName("jq")} with Set-DifferentialEnvironment.ps1.");
        }

        Dictionary<string, string?> environment = new(NeutralEnvironment);
        foreach (KeyValuePair<string, string?> pair in run.Environment)
        {
            environment[pair.Key] = pair.Value;
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-jq-");
        try
        {
            DifferentialCase differentialCase = new(["json"], arguments)
            {
                StandardInput = Encoding.UTF8.GetBytes(run.StandardInput),
                Environment = environment,
            };
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), jq, SnipExecutablePath)
                .RunAsync(differentialCase, Fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"jq {string.Join(' ', arguments)}{Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private sealed class JqRun
    {
        public string StandardInput { get; init; } = string.Empty;

        public Dictionary<string, string?> Environment { get; } = [];
    }
}
