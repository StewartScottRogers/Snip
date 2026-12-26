# Snip code-quality audit

Measured 2026-12-18 07:12. Thresholds: line 100%, branch 100%, cyclomatic complexity 10, CRAP 30.

## Libraries

| Library | Line % | Branch % | Members | Failing | Worst CRAP |
| --- | ---: | ---: | ---: | ---: | ---: |
| Snip.Gdu.Options.UnitLibrary | 79.27 | 77.02 | 226 | 46 | 5493.59 |

## Snip.Gdu.Options.UnitLibrary - 46 failing member(s)

| Member | Where | Line % | Branch % | Cx | CRAP | Fails | Uncovered lines |
| --- | --- | ---: | ---: | ---: | ---: | --- | --- |
| `Runner.TryMatchAtCurrentPosition(System.ReadOnlySpan<char>)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:612 | 36.34 | 15.97 | 144 | 5493.59 | line branch complexity crap | 640, 641, 642, 659, 660, 661, 662, 695, 696, 697, 699, 700 (+235 more) |
| `Runner.TryMatchAtCurrentPosition(System.ReadOnlySpan<char>)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:375 | 61.76 | 46.25 | 80 | 437.74 | line branch complexity crap | 385, 386, 387, 410, 411, 412, 437, 438, 439, 440, 441, 442 (+27 more) |
| `GduYamlReader.KeyEnd(string, int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduYamlReader.cs:168 | 87.5 | 87.5 | 24 | 25.12 | line branch complexity | 176, 177 |
| `GduYamlReader.FlowItems(string, char, int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduYamlReader.cs:237 | 100 | 95.45 | 22 | 22 | branch complexity |  |
| `Runner.Scan(System.ReadOnlySpan<char>)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:171 | 41.67 | 50 | 8 | 20.7 | line branch | 176, 177, 178, 179, 180, 181, 182 |
| `GduYamlReader.WithoutComment(string)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduYamlReader.cs:62 | 100 | 100 | 18 | 18 | complexity |  |
| `GduFlagParser.ParseLong(string)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduFlagParser.cs:66 | 100 | 100 | 16 | 16 | complexity |  |
| `GoCsv.ReadQuoted(string, ref int, out string)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GoCsv.cs:62 | 100 | 100 | 16 | 16 | complexity |  |
| `GduYamlReader.ClosingQuote(string, int, int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduYamlReader.cs:194 | 100 | 100 | 16 | 16 | complexity |  |
| `GduYamlScalar.get_IsNull()` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduYamlNode.cs:14 | 100 | 100 | 14 | 14 | complexity |  |
| `GduYamlReader.ReadMapping(int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduYamlReader.cs:130 | 100 | 100 | 14 | 14 | complexity |  |
| `GoQuote.EscapeOther(System.Text.Rune)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GoQuote.cs:36 | 100 | 100 | 14 | 14 | complexity |  |
| `GoStrconv.ParseInt(string, out long)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GoStrconv.cs:25 | 100 | 100 | 14 | 14 | complexity |  |
| `GduYamlReader.ReadNested(int, int, bool)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduYamlReader.cs:157 | 100 | 91.67 | 12 | 12 | branch complexity |  |
| `GoStrconv.DigitValue(char)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GoStrconv.cs:94 | 100 | 83.33 | 12 | 12 | branch complexity |  |
| `GoStrconv.ParseUnsigned(string, out ulong)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GoStrconv.cs:45 | 100 | 100 | 12 | 12 | complexity |  |
| `GoQuote.Escape(System.Text.Rune)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GoQuote.cs:21 | 100 | 100 | 12 | 12 | complexity |  |
| `GoStrconv.UnderscoresBetweenDigits(string, int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GoStrconv.cs:103 | 100 | 100 | 12 | 12 | complexity |  |
| `GduYamlDecoder.DecodeScalar(Snip.Gdu.Options.GduYamlScalar, Snip.Gdu.Options.GduSettingKind, string, out Snip.Gdu.Options.GduSettingValue)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduYamlDecoder.cs:47 | 100 | 100 | 12 | 12 | complexity |  |
| `GduFlagParser.ParseShorthand(ref string)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduFlagParser.cs:110 | 100 | 100 | 12 | 12 | complexity |  |
| `GduConfigApplier.CheckField(Snip.Gdu.Options.GduConfigField, Snip.Gdu.Options.GduYamlNode, string)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduConfigApplier.cs:100 | 100 | 100 | 12 | 12 | complexity |  |
| `GduTimeFilter.UnitNanoseconds(string)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduTimeFilter.cs:105 | 100 | 100 | 12 | 12 | complexity |  |
| `GduConfigApplier.Apply(string)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduConfigApplier.cs:23 | 100 | 100 | 12 | 12 | complexity |  |
| `Runner.TryMatchAtCurrentPosition(System.ReadOnlySpan<char>)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:214 | 83.33 | 60 | 10 | 10.46 | line branch | 230, 231, 232, 235, 236, 237, 276, 277, 278 |
| `GduYamlDecoder.Tag(Snip.Gdu.Options.GduYamlScalar)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduYamlDecoder.cs:85 | 86.67 | 90 | 10 | 10.24 | line branch | 92, 93 |
| `GduFlagParser.ParseValue(Snip.Gdu.Options.GduSetting, string, out Snip.Gdu.Options.GduSettingValue)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduFlagParser.cs:154 | 100 | 85.71 | 7 | 7 | branch |  |
| `Runner.Scan(System.ReadOnlySpan<char>)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:341 | 50 | 75 | 4 | 6 | line branch | 344, 345, 346 |
| `GduConfigLoader.DefaultConfigFile()` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduConfigLoader.cs:56 | 100 | 83.33 | 6 | 6 | branch |  |
| `Runner.<TryMatchAtCurrentPosition>g__UncaptureUntil|2_0(int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:299 | 0 | 0 | 2 | 6 | line branch | 299, 300, 301, 302, 303, 304 |
| `Runner.TryFindNextPossibleStartingPosition(System.ReadOnlySpan<char>)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:590 | 72.73 | 50 | 4 | 4.32 | line branch | 601, 604, 605 |
| `Runner.TryFindNextPossibleStartingPosition(System.ReadOnlySpan<char>)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:353 | 90.91 | 75 | 4 | 4.01 | line branch | 364 |
| `Runner.Scan(System.ReadOnlySpan<char>)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:578 | 100 | 75 | 4 | 4 | branch |  |
| `Runner.<TryMatchAtCurrentPosition>g__UncaptureUntil|2_0(int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:536 | 50 | 50 | 2 | 2.5 | line branch | 538, 539, 540 |
| `Runner.<TryMatchAtCurrentPosition>g__UncaptureUntil|2_0(int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:1285 | 50 | 50 | 2 | 2.5 | line branch | 1287, 1288, 1289 |
| `<RegexGenerator_g>F3C1A60ABA68B34EDDD39D651951B831C3D301C1E86A9DACA16AF25EC97916C73__Utilities.StackPush(ref int[], ref int, int, int, int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:1371 | 91.67 | 50 | 2 | 2 | line branch | 1385 |
| `<RegexGenerator_g>F3C1A60ABA68B34EDDD39D651951B831C3D301C1E86A9DACA16AF25EC97916C73__Utilities..cctor()` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:1302 | 100 | 50 | 2 | 2 | branch |  |
| `<RegexGenerator_g>F3C1A60ABA68B34EDDD39D651951B831C3D301C1E86A9DACA16AF25EC97916C73__Utilities.<StackPush>g__WithResize|3_0(ref int[], ref int, int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:1335 | 0 | 100 | 1 | 2 | line | 1335, 1336, 1337, 1338 |
| `<RegexGenerator_g>F3C1A60ABA68B34EDDD39D651951B831C3D301C1E86A9DACA16AF25EC97916C73__Utilities.StackPush(ref int[], ref int, int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:1318 | 90 | 50 | 2 | 2 | line branch | 1330 |
| `<RegexGenerator_g>F3C1A60ABA68B34EDDD39D651951B831C3D301C1E86A9DACA16AF25EC97916C73__Utilities.StackPush(ref int[], ref int, int, int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:1344 | 90.91 | 50 | 2 | 2 | line branch | 1357 |
| `<RegexGenerator_g>F3C1A60ABA68B34EDDD39D651951B831C3D301C1E86A9DACA16AF25EC97916C73__Utilities.StackPop(int[], ref int, out int, out int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:1310 | 0 | 100 | 1 | 2 | line | 1310, 1311, 1312, 1313 |
| `<>c.<.cctor>b__6_9(Snip.Gdu.Options.GduOptions)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduSettings.cs:21 | 0 | 100 | 1 | 2 | line | 21 |
| `<>c.<.cctor>b__6_16(Snip.Gdu.Options.GduOptions)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduSettings.cs:25 | 0 | 100 | 1 | 2 | line | 25 |
| `<>c.<.cctor>b__6_11(Snip.Gdu.Options.GduOptions)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduSettings.cs:22 | 0 | 100 | 1 | 2 | line | 22 |
| `<RegexGenerator_g>F3C1A60ABA68B34EDDD39D651951B831C3D301C1E86A9DACA16AF25EC97916C73__Utilities.<StackPush>g__WithResize|4_0(ref int[], ref int, int, int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:1362 | 0 | 100 | 1 | 2 | line | 1362, 1363, 1364, 1365 |
| `<RegexGenerator_g>F3C1A60ABA68B34EDDD39D651951B831C3D301C1E86A9DACA16AF25EC97916C73__Utilities.<StackPush>g__WithResize|5_0(ref int[], ref int, int, int, int)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\obj\Debug\net10.0\System.Text.RegularExpressions.Generator\System.Text.RegularExpressions.Generator.RegexGenerator\RegexGenerator.g.cs:1390 | 0 | 100 | 1 | 2 | line | 1390, 1391, 1392, 1393 |
| `GduSettings.FindShorthand(char)` | Original\Gdu\Snip.Gdu.Options.UnitLibrary\GduSettings.cs:85 | 100 | 50 | 2 | 2 | branch |  |

## Coverage exclusions in production code

- `Conformance\Harness\Snip.Conformance.UnitLibrary\ChildProcessRunner.cs:9` - [ExcludeFromCodeCoverage(Justification = "Needs a real child process; covered by Snip.Conformance.IntegrationTests (ADR-0008).")]
- `Hosts\Mcp\Snip.Mcp\Program.cs:6` - [ExcludeFromCodeCoverage(Justification = "Serves the process's real standard streams, which a unit test cannot replace; Snip.Mcp.IntegrationTests runs it (ADR-0010).")]
- `Hosts\Mcp\Snip.Mcp.Protocol.UnitLibrary\McpJsonContext.cs:10` - [ExcludeFromCodeCoverage(Justification = "The JSON source generator writes every member (ADR-0006).")]
- `Original\Duff\Snip.Duff.UnitLibrary\DiskDuffFileSystem.cs:49` - [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
- `Original\Duff\Snip.Duff.UnitLibrary\UnixDuffFileStatus.cs:10` - [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
- `Original\Eza\Snip.Eza.Metadata.UnitLibrary\Reading\SystemEntryMetadataReader.cs:17` - [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
- `Original\Eza\Snip.Eza.Metadata.UnitLibrary\Reading\UnixAccountNames.cs:11` - [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
- `Original\Eza\Snip.Eza.Metadata.UnitLibrary\Reading\UnixFileStatus.cs:13` - [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
- `Original\Fd\Snip.Fd.Exec.UnitLibrary\ProcessCommandLauncher.cs:18` - [ExcludeFromCodeCoverage(Justification = "Needs a real child process; covered by Snip.Fd.Exec.IntegrationTests (ADR-0008).")]
- `Original\Fd\Snip.Fd.Filters.UnitLibrary\UnixAccountLookup.cs:12` - [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
- `Original\Fd\Snip.Fd.UnitLibrary\UnixFileOwnerReader.cs:14` - [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
- `Original\Fzf\Snip.Fzf.UnitLibrary\FzfDiskDefaultOptionsFile.cs:15` - [ExcludeFromCodeCoverage(Justification = "The real disk edge: the error text differs by platform, so no single platform's tests reach every branch.")]
- `Original\Ripgrep\Snip.Ripgrep.Searcher.UnitLibrary\Preprocessing\SystemChildProcessStarter.cs:9` - [ExcludeFromCodeCoverage(Justification = "Needs a real child process; only an Integration test may start one (ADR-0008).")]
- `Original\Ripgrep\Snip.Ripgrep.Searcher.UnitLibrary\Preprocessing\SystemChildProcessStarter.cs:37` - [ExcludeFromCodeCoverage(Justification = "Needs a real child process; only an Integration test may start one (ADR-0008).")]
- `Shared\Walk\Snip.Walk.UnitLibrary\DiskWalkFileSystem.cs:37` - [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
- `Shared\Walk\Snip.Walk.UnitLibrary\UnixFollowedFile.cs:11` - [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]

**46 failing member(s) across 1 production assembly/assemblies.**
