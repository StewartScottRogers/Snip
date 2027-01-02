The tests are mostly sound: I file 21 findings, 9 of them High. All method steps were run, and the audited tree is unchanged (`git status` is clean).

**Step 0, scan.** I read all 497 candidates, and the triage file has 497 lines. I filed 10 and dismissed 487:

| Dismissal reason | Count |
| --- | --- |
| `scanner-misread` (mostly assert helpers it did not see, and words after `Throws` that are not a type) | 402 |
| `name-promises-only-existence` | 66 |
| `checked-exactly` | 16 |
| `value-cannot-matter` | 3 |

The scan gave no `commented-test`, `commented-assertion` or `unasserted-fake-value` candidates. One more weak assertion (`UnixSpawnRequestTests`) came from an extra scan of my own.

**Steps 1 and 2, tests read.** I covered 339 tests in the six twins:
- **All tests:** Eza.Options (47), UnixPaths (35) and Miller.Dsl.Evaluator (98). In the large Miller files I read the method bodies but not every `DataRow`.
- **Spread samples:** 52 of Agate, 55 of Sql and 52 of Ripgrep.Matcher.

**Step 3, mutation (seed 863153).** The prompt names no earlier audited commit, so I took the three largest libraries. The other three were drawn.

| Library | Chosen | Score | Killed | Timed out | Survived | Did not build |
| --- | --- | --- | --- | --- | --- | --- |
| Snip.Csvkit.Sql | largest | 0.9459 | 35 | 0 | 2 | 3 |
| Snip.Csvkit.Agate | largest | 0.925 | 36 | 1 | 3 | 0 |
| Snip.Ripgrep.Matcher | largest | 0.7949 | 29 | 2 | 8 | 1 |
| Snip.Miller.Dsl.Evaluator | drawn | 0.72 | 17 | 1 | 7 | 0 |
| Snip.UnixPaths | drawn | 0.56 | 14 | 0 | 11 | 0 |
| Snip.Eza.Options | drawn | 1.0 | 25 | 0 | 0 | 0 |

**Survivors not filed:**
- **UnixPaths (all 11):** this run was on Windows. Ten are in native Unix or macOS code whose tests are skipped here, so its score says nothing about Linux. The `PathFiles.cs:47` one changes nothing visible on either system.
- **Changes only when stack checks run:** `DslCompiler.cs:137`.
- **Changes only the engine or an extra guard, by my reading of the code:** `Pcre2Checks.cs:84` and `Pcre2ExpressionWriter.cs:34`.
- **Only an extreme boundary, or no effect:** `SupplementaryStandIns.cs:104`, `Pcre2CharacterInstructions.cs:179` and `PyTimeParseSums.cs:175`.
- **Same finding key as a filed survivor:** `DslLocalVariableWarnings.cs:57` and `RustExpressions.cs:52`. They are described in that finding's evidence.

I reran one filed mutant (`DslCollectionAccess.cs:214:<=`) with its `-Site` command and it survived again. The other mutant findings rest on the sampled runs. The user-visible effects I give are read from the code; I did not run a mutated snip. I did not open ADRs, tasks or history, so no finding carries a phase 2 note.

```json
{
  "auditor": "quality",
  "commit": "270dacfcf7ea27ff44f225dc060cee486a97efc7",
  "fingerprint": "afa97b4952c84a97205581e503ef4125956e8f78fbc2efd26fcb45b230f2fac4",
  "findings": [
    {
      "key": "quality:Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/IifFunction.cs:Invoke-lt:surviving-mutant",
      "title": "iif() loop bound can change so that a true else value reads past the arguments, and no test fails",
      "severity": "High",
      "location": "Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/IifFunction.cs:28",
      "evidence": "Mutant 'condition + 1 < arguments.Count' -> 'condition + 1 <= arguments.Count' survived. With it the else value is tested as a condition, and when it is true arguments[condition + 1] is past the end, so a query such as iif(0, 'y', 5) would fail with an index exception instead of giving 5. Every else value reached in IifFunctionTests is non-numeric text ('n', 'c'), which is never true, so no row tells the two apart.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/IifFunction.cs:28:<' -Member Invoke -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/IifFunction.cs:28:<"
      }
    },
    {
      "key": "quality:Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Evaluation/SqlLikePattern.cs:TryMatchOne-ge:surviving-mutant",
      "title": "LIKE's end-of-pattern check can refuse a U+0000 in the pattern and no test fails",
      "severity": "High",
      "location": "Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Evaluation/SqlLikePattern.cs:43",
      "evidence": "Mutant 'wanted >= 0' -> 'wanted > 0' survived. Peek gives -1 past the end and the code point otherwise, and SqlPatternCharacters.Of keeps U+0000 as 0, so with the mutant a pattern holding U+0000 never matches the same text. That changes the rows a query gives. No test matches a pattern with a zero character. It is an edge case, but it decides a match.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Evaluation/SqlLikePattern.cs:43:>=' -Member TryMatchOne -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Evaluation/SqlLikePattern.cs:43:>="
      }
    },
    {
      "key": "quality:Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslCollectionAccess.cs:UnaliasRaw-le:surviving-mutant",
      "title": "Array slices that end at -1 can come back empty and no test fails",
      "severity": "High",
      "location": "Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslCollectionAccess.cs:214",
      "evidence": "Mutant 'index <= -1' -> 'index < -1' survived, and survived again when rerun with -Site. Slice uses UnaliasRaw for both bounds, so with the mutant the upper bound -1 stays position -1 and x[1:-1], the usual way to say 'to the end', gives [] instead of the whole array. No test slices an array with an upper bound of -1.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslCollectionAccess.cs:214:<=' -Member UnaliasRaw -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslCollectionAccess.cs:214:<="
      }
    },
    {
      "key": "quality:Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslCollectionAccess.cs:UnaliasRaw-ge:surviving-mutant",
      "title": "Array slices whose upper bound is 1 can come back empty and no test fails",
      "severity": "High",
      "location": "Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslCollectionAccess.cs:209",
      "evidence": "Mutant 'if (index >= 1)' -> 'if (index > 1)' survived. With it index 1 falls through to -1: as a lower bound Math.Max(..., 0) hides that, but as an upper bound it makes x[1:1] give [] instead of the first element. No test slices an array with an upper bound of 1.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslCollectionAccess.cs:209:>=' -Member UnaliasRaw -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslCollectionAccess.cs:209:>="
      }
    },
    {
      "key": "quality:Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslLocalVariableWarnings.cs:NoteLocal-true:surviving-mutant",
      "title": "put -W can refuse every program that assigns or reads a local variable and no test fails",
      "severity": "High",
      "location": "Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslLocalVariableWarnings.cs:52",
      "evidence": "Mutant 'return true' -> 'return false' at line 52 (a local that is written) survived, and so did the same change at line 57 (a local read after it was written). NoteLocal's result becomes hadWarnings in DslVerbBuilder, and under -W WarningsEndTheRun then fails the command with 'mlr: Exiting due to warnings treated as fatal.' although no warning was printed. The clean -W case in DslWarningsAndStrictModeMeasuredTests, '$d = 1', has no local variable, and the -w cases do not look at the result.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslLocalVariableWarnings.cs:52:true' -Member NoteLocal -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslLocalVariableWarnings.cs:52:true"
      }
    },
    {
      "key": "quality:Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslStringLiterals.cs:IsValidRune-le:surviving-mutant",
      "title": "The escape for the last code point, \\U0010FFFF, can stop working and no test fails",
      "severity": "High",
      "location": "Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslStringLiterals.cs:177",
      "evidence": "Mutant 'codePoint <= 0x10FFFF' -> 'codePoint < 0x10FFFF' survived. With it the DSL string \"\\U0010FFFF\" is written as its ten literal characters instead of the character, which changes output bytes. DslStringLiteralsTests pins \\U00110000, just past the limit, but not the limit itself.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslStringLiterals.cs:177:<=' -Member IsValidRune -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslStringLiterals.cs:177:<="
      }
    },
    {
      "key": "quality:Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Verbs/FilterUsage.cs:Text-gt:surviving-mutant",
      "title": "The body of the filter verb's help can change and HelpPrintsTheMeasuredUsage still passes",
      "severity": "High",
      "location": "Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Verbs/FilterUsage.cs:85",
      "evidence": "Mutant '$x > 0.002;' -> '$x >= 0.002;' inside the usage text survived, so the bytes that 'filter --help' prints changed unnoticed. DslVerbsTests.HelpPrintsTheMeasuredUsage says it checks the measured usage, but asserts only the first line, the number of line feeds (78 or 84) and the last sentence. Any change inside a line of the put or filter help passes this library's tests.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Verbs/FilterUsage.cs:85:>' -Member Text -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Verbs/FilterUsage.cs:85:>"
      }
    },
    {
      "key": "quality:Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RustExpressions.cs:RustExpressions-false:surviving-mutant",
      "title": "Valid text can be searched with the expression meant for invalid bytes and no test fails",
      "severity": "High",
      "location": "Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RustExpressions.cs:48",
      "evidence": "Mutant 'Compile(null, isForInvalid: false)' -> 'isForInvalid: true' at line 48 (the plain expression most texts use) survived, and so did the same change at line 52 (forOtherWords). The expression for invalid text leaves out U+FFFF, which stands for an invalid byte ('.' becomes '[^\\n\\uFFFF]'). In valid text U+FFFF is a real character, so with the mutant '.' no longer matches it and a line can go missing from the output. InvalidTextRewriterTests pins the rewriting, but no test searches valid text that holds U+FFFF. It is a rare character, but the choice between the two expressions is unchecked.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RustExpressions.cs:48:false' -Member RustExpressions -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RustExpressions.cs:48:false"
      }
    },
    {
      "key": "quality:Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RipgrepMatcher.cs:SeesAroundRecordsWith-or:surviving-mutant",
      "title": "The -U --null-data rule for ^, $, \\A and \\z can be broken and the matcher's tests still pass",
      "severity": "Medium",
      "location": "Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RipgrepMatcher.cs:186",
      "evidence": "Mutant 'atom.IsWholeTextAnchor || atom.Text is \"^\" or \"$\"' -> '&&' survived. It changes which patterns set SeesAroundRecords, which LineText.Of uses to decide whether the NULs around a record are part of the searched text, and MatchReporter uses too. No test in any Ripgrep unit test project names SeesAroundRecords. Medium, because the decision reaches the output only through other libraries, whose tests this run did not execute.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RipgrepMatcher.cs:186:||' -Member SeesAroundRecordsWith -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RipgrepMatcher.cs:186:||"
      }
    },
    {
      "key": "quality:Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/CompiledPattern.cs:CompiledPattern-or:surviving-mutant",
      "title": "The short time limit before the fallback engine takes over can be lost and no test fails",
      "severity": "Medium",
      "location": "Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/CompiledPattern.cs:55",
      "evidence": "Mutant 'simulatesWhenSlow || linear is not null' -> '&&' survived. hasOther picks LinearFallbackLimit (5 seconds) over BacktrackingLimit (30 seconds). With the mutant a pattern that has only one other way to search backtracks for 30 seconds before it falls back. CompiledPatternTests and others set a short LinearFallbackLimit, but never check that it is the limit used, so they pass either way.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/CompiledPattern.cs:55:||' -Member CompiledPattern -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/CompiledPattern.cs:55:||"
      }
    },
    {
      "key": "quality:Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/IsoDate/PythonDateTimeArguments.cs:AddDays-lt:surviving-mutant",
      "title": "AddDays can refuse 0001-01-01, the first valid date, and no test fails",
      "severity": "Medium",
      "location": "Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/IsoDate/PythonDateTimeArguments.cs:67",
      "evidence": "Mutant 'dayNumber < DateOnly.MinValue.DayNumber' -> '<=' survived. With it an ISO week or ordinal date that falls on 0001-01-01 (such as 0001-001) raises OverflowError 'date value out of range' instead of giving the date. IsoDates uses AddDays for week and ordinal dates, and no test reaches the lower bound.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/IsoDate/PythonDateTimeArguments.cs:67:<' -Member AddDays -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/IsoDate/PythonDateTimeArguments.cs:67:<"
      }
    },
    {
      "key": "quality:Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/IsoDate/PythonDateTimeArguments.cs:AddDays-gt:surviving-mutant",
      "title": "AddDays can refuse 9999-12-31, the last valid date, and no test fails",
      "severity": "Medium",
      "location": "Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/IsoDate/PythonDateTimeArguments.cs:67",
      "evidence": "Mutant 'dayNumber > DateOnly.MaxValue.DayNumber' -> '>=' survived. With it the ordinal date 9999-365, a common 'no end date' value, raises OverflowError instead of giving 9999-12-31. No test reaches the upper bound.",
      "reproduction": {
        "command": "powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site 'Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/IsoDate/PythonDateTimeArguments.cs:67:>' -Member AddDays -ExcludeBaselineFailures -TimeoutSeconds 300",
        "expected": "The mutant is killed.",
        "actual": "The mutant survived.",
        "mutation": "Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/IsoDate/PythonDateTimeArguments.cs:67:>"
      }
    },
    {
      "key": "quality:Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection/AbortActionTests.cs:Abort_ExitsWithCode130_AndStopsTheList:name-lies",
      "title": "Abort_ExitsWithCode130_AndStopsTheList never asserts exit code 130",
      "severity": "High",
      "location": "Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection/AbortActionTests.cs:19",
      "evidence": "The name states exit code 130, but the only outcome check is Assert.AreSame(FzfExitRequest.Abort, harness.Finder.ExitRequest); and 130 appears only in a comment. The next test in the file, AbortThenAccept_OnlyAborts, does assert Assert.AreEqual(130, harness.Finder.ExitRequest!.ExitCode). Mitigation: FzfExitRequestTests.Abort_PrintsNothing_ExitCode130 pins the number on the shared FzfExitRequest.Abort, so a changed code would be caught there, not by this test. Filed High because the method files every name that states a number its body does not assert.",
      "reproduction": {
        "command": "Get-Content Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection/AbortActionTests.cs | Select-Object -Skip 9 -First 11 | Select-String -Pattern 'Assert.*130'",
        "expected": "A match: the test asserts exit code 130.",
        "actual": "No match: the test compares only the request object."
      }
    },
    {
      "key": "quality:Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepEnvironmentTests.cs:FindOutputFile_StreamWriter_AsksTheProcess:no-assertion",
      "title": "FindOutputFile_StreamWriter_AsksTheProcess has no assertion, so it cannot tell whether the process is asked",
      "severity": "Medium",
      "location": "Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepEnvironmentTests.cs:28",
      "evidence": "The body discards the result: _ = RipgrepEnvironment.ForThisMachine().FindOutputFile(...). Its comment says 'only that it is asked for is pinned', but nothing pins that: a FindOutputFile that always returned null would pass. IsReadable_StreamReader_AsksTheProcess in the same file shows how, by passing the question in as a delegate and asserting both answers.",
      "reproduction": {
        "command": "Get-Content Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepEnvironmentTests.cs | Select-Object -Skip 21 -First 8 | Select-String -Pattern 'Assert'",
        "expected": "A match: the test asserts that the process was asked.",
        "actual": "No match: the test has no assertion."
      }
    },
    {
      "key": "quality:Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:RunAsync_BordersAndLabels_AreDrawnAroundTheSections:weak-assertion",
      "title": "RunAsync_BordersAndLabels_AreDrawnAroundTheSections checks one corner and one label only",
      "severity": "Low",
      "location": "Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:186",
      "evidence": "The test sets an outer border and label, a list label ' files ', a header with an inline border and a footer with an inline border, but its only check is await run.SeesAsync(\"┌\", \" all \"); - the outer border's corner and label. Header, footer and list borders and the list label could all be missing and it would pass, though the name says they are drawn around the sections.",
      "reproduction": {
        "command": "Select-String -Path Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs -Pattern 'AreDrawnAroundTheSections' -Context 0,6",
        "expected": "The test checks the header, footer and list sections it configures.",
        "actual": "The only check is await run.SeesAsync(\"┌\", \" all \");"
      }
    },
    {
      "key": "quality:Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDatabaseTests.cs:Append_DirectoryGone_SaysWhy:weak-assertion",
      "title": "Append_DirectoryGone_SaysWhy asserts only that some text came back, not the reason",
      "severity": "Low",
      "location": "Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDatabaseTests.cs:114",
      "evidence": "The only check is Assert.IsNotNull(BadgerDatabaseWriter.Append(...)). Append returns the reason as text, and the name promises it says why, but an empty or unrelated message (such as its key-too-long one) would also pass.",
      "reproduction": {
        "command": "Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDatabaseTests.cs -Pattern 'Append_DirectoryGone_SaysWhy' -Context 0,3",
        "expected": "The test compares the text with the reason.",
        "actual": "The only check is Assert.IsNotNull(BadgerDatabaseWriter.Append(...))."
      }
    },
    {
      "key": "quality:Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:FindRefusal_DirectoryThatCannotBeListed_GivesTheReason:weak-assertion",
      "title": "FindRefusal_DirectoryThatCannotBeListed_GivesTheReason never looks at the reason",
      "severity": "Low",
      "location": "Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:51",
      "evidence": "Both checks are IsNotNull: of New().FindRefusal() and of New().Empty(). FindRefusal can also answer 'it is not a directory' or 'it is not a badger database', and either would pass here although it is not why the directory cannot be listed. Other tests in the file compare the exact text.",
      "reproduction": {
        "command": "Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs -Pattern 'FindRefusal_DirectoryThatCannotBeListed_GivesTheReason' -Context 0,6",
        "expected": "The test compares the refusal with the listing failure's text.",
        "actual": "The only checks are Assert.IsNotNull(New().FindRefusal()); and Assert.IsNotNull(New().Empty());"
      }
    },
    {
      "key": "quality:Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:Create_BelowAFile_SaysWhy:weak-assertion",
      "title": "Create_BelowAFile_SaysWhy asserts only that some text came back, not the reason",
      "severity": "Low",
      "location": "Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:91",
      "evidence": "The only check is Assert.IsNotNull(new BadgerDirectory(...).Create()). Create returns the failure's message and the name promises it says why, but an empty or wrong message would pass.",
      "reproduction": {
        "command": "Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs -Pattern 'Create_BelowAFile_SaysWhy' -Context 0,5",
        "expected": "The test checks the text of the reason.",
        "actual": "The only check is an Assert.IsNotNull of the returned text."
      }
    },
    {
      "key": "quality:Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerScanStoreTests.cs:StoreScan_NothingCanBeWritten_ShowsTheScanAllTheSame:weak-assertion",
      "title": "StoreScan_NothingCanBeWritten_ShowsTheScanAllTheSame does not check that the tree shown is the scan",
      "severity": "Low",
      "location": "Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerScanStoreTests.cs:76",
      "evidence": "Assert.IsNotNull(outcome.Root) is the only check of the outcome. The name says the scan is shown all the same, but an empty or wrong tree would pass: nothing compares it with the Tree() the test scanned.",
      "reproduction": {
        "command": "Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerScanStoreTests.cs -Pattern 'StoreScan_NothingCanBeWritten_ShowsTheScanAllTheSame' -Context 0,10",
        "expected": "The test compares the tree with the one scanned.",
        "actual": "The outcome's only check is Assert.IsNotNull(outcome.Root);"
      }
    },
    {
      "key": "quality:Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabaseFileWriterTests.cs:StoreScan_DirectoryRemovedMeanwhile_StillShowsTheScan:weak-assertion",
      "title": "Three StoreScan tests say the scan is still shown but check only that some root exists",
      "severity": "Low",
      "location": "Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabaseFileWriterTests.cs:91",
      "evidence": "Assert.IsNotNull(shown.Root) is the only check of the scan shown in StoreScan_DirectoryRemovedMeanwhile_StillShowsTheScan (line 91), StoreScan_AnotherFilePutThereMeanwhile_IsKeptAndTheScanShown (line 41) and StoreScan_PipePutThereMeanwhile_IsKeptAndTheScanShown (line 54). ScanDatabase.StoreScanInFile does not return the scan itself but a tree built again from the stored items, so an empty or damaged tree would pass all three. The tests do check exactly what is left on the disk. Filed as one finding because all three use the same StoreWhile helper and have the same gap.",
      "reproduction": {
        "command": "Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabaseFileWriterTests.cs -Pattern 'shown\\.Root'",
        "expected": "The tests compare the tree shown with the one scanned.",
        "actual": "Lines 41, 54 and 91 are each Assert.IsNotNull(shown.Root);"
      }
    },
    {
      "key": "quality:Shared/ProgramStart/Snip.ProgramStart.UnitTests/UnixSpawnRequestTests.cs:VariablesOfThisProcess_WithNothingSet_GivesItsOwn:weak-assertion",
      "title": "VariablesOfThisProcess_WithNothingSet_GivesItsOwn checks only that the list is not empty",
      "severity": "Low",
      "location": "Shared/ProgramStart/Snip.ProgramStart.UnitTests/UnixSpawnRequestTests.cs:28",
      "evidence": "The only check is Assert.IsNotEmpty(UnixSpawnRequest.VariablesOfThisProcess());. The name promises the process's own variables, each as name=value, but one wrong entry would pass. The test after it checks only PATH and SNIP_ADDED, both of which it sets itself, so no test checks that a variable of the process reaches the started program with its value.",
      "reproduction": {
        "command": "Select-String -Path Shared/ProgramStart/Snip.ProgramStart.UnitTests/UnixSpawnRequestTests.cs -Pattern 'IsNotEmpty'",
        "expected": "No match: the test compares the list with the process's own variables.",
        "actual": "UnixSpawnRequestTests.cs:28: Assert.IsNotEmpty(UnixSpawnRequest.VariablesOfThisProcess());"
      }
    }
  ],
  "reaudits": [],
  "metrics": {
    "method.librariesMutated": 6,
    "method.testsRead": 836,
    "mutationScore.Snip.Csvkit.Sql.UnitLibrary": 0.9459,
    "mutationScore.Snip.Csvkit.Agate.UnitLibrary": 0.925,
    "mutationScore.Snip.Ripgrep.Matcher.UnitLibrary": 0.7949,
    "mutationScore.Snip.Miller.Dsl.Evaluator.UnitLibrary": 0.72,
    "mutationScore.Snip.UnixPaths.UnitLibrary": 0.56,
    "mutationScore.Snip.Eza.Options.UnitLibrary": 1.0
  }
}
```