<#
.SYNOPSIS
  Fails unless moving the rolling `preview` tag to -Commit leaves it where it is or moves it to a
  newer commit: never to an older or an unrelated one, and never when that cannot be told (ADR-0362).

.DESCRIPTION
  Run by release.yml's release job on a push to master, just before it remakes the `preview`
  release. It asks the clone's origin where the tag is now, so a tag moved since the clone was made
  counts, and passes only when:

    - origin answered and has no `preview` tag, so there is nothing to move back; or
    - the tag's commit is -Commit itself (a rerun that adds a macOS build that was missing); or
    - the tag's commit is an ancestor of -Commit.

  Everything else is a line starting FAIL and exit code 1: -Commit is older than the tag, the two
  are on separate histories, -Commit is not in the clone, or git could not answer. A passed check is
  one ok line and exit code 0. The clone needs its whole history: in a shallow one an ancestor can
  go unseen, which fails the check and never passes it.

.PARAMETER Repository
  The clone to ask, with the whole history of -Commit.

.PARAMETER Commit
  The full hash of the commit `preview` is to be made at.

.PARAMETER SelfTest
  Makes an origin and a clone in a temporary folder and checks the verdicts for a newer, the same,
  an older, an unrelated and a missing commit, a malformed one, an annotated tag, a tag moved after
  the clone was made, no tag, and an origin that does not answer.

.EXAMPLE
  ./.github/release/Test-PreviewMovesForward.ps1 -Repository . -Commit $env:GITHUB_SHA

.EXAMPLE
  powershell -NoProfile -File .github/release/Test-PreviewMovesForward.ps1 -SelfTest
#>
[CmdletBinding()]
param(
    [string]$Repository,
    [string]$Commit,
    [switch]$SelfTest
)
$ErrorActionPreference = 'Stop'

function Test-PreviewMovesForward([string]$Clone, [string]$NewCommit) {
    # One output line: FAIL and why, or ok and why.
    if ($NewCommit -cnotmatch '^[0-9a-f]{40}$') { return "FAIL '$NewCommit' is not a full commit hash" }

    git -C $Clone cat-file -e "$NewCommit^{commit}" | Out-Null
    if ($LASTEXITCODE -ne 0) { return "FAIL commit $NewCommit is not in the clone" }

    $listed = @(git -C $Clone ls-remote origin refs/tags/preview)
    if ($LASTEXITCODE -ne 0) { return 'FAIL origin did not say where the preview tag is' }
    if ($listed.Count -eq 0) { return "ok   there is no preview tag yet: it can be made at $NewCommit" }

    git -C $Clone fetch --quiet --no-tags origin '+refs/tags/preview:refs/tags/preview' | Out-Null
    if ($LASTEXITCODE -ne 0) { return 'FAIL the preview tag could not be fetched from origin' }
    $current = [string](git -C $Clone rev-parse --verify --quiet 'refs/tags/preview^{commit}')
    if ($LASTEXITCODE -ne 0 -or $current -cnotmatch '^[0-9a-f]{40}$') { return 'FAIL the preview tag does not name a commit' }
    if ($current -ceq $NewCommit) { return "ok   preview is at $current already: it stays there" }

    # Exit code 0 is an ancestor, 1 is not one, and anything else is an error.
    git -C $Clone merge-base --is-ancestor $current $NewCommit | Out-Null
    if ($LASTEXITCODE -eq 0) { return "ok   preview moves forward from $current to $NewCommit" }
    if ($LASTEXITCODE -eq 1) { return "FAIL preview is at $current, which $NewCommit does not come after: it is not moved back" }
    return "FAIL git could not compare $current with $NewCommit"
}

# ---------------------------------------------------------------------------------------------
# Self-test: an origin and a clone in a temporary folder.

function Invoke-SampleGit {
    $output = git -c user.name=sample -c user.email=sample@example.invalid -c commit.gpgsign=false -c tag.gpgsign=false @args
    if ($LASTEXITCODE -ne 0) { throw "git $args failed" }
    return $output
}

function New-SampleCommit([string]$Directory, [string]$Message) {
    Invoke-SampleGit -C $Directory commit --quiet --allow-empty -m $Message | Out-Null
    return [string](Invoke-SampleGit -C $Directory rev-parse HEAD)
}

function Invoke-SelfTest {
    $root = Join-Path ([System.IO.Path]::GetTempPath()) ('Test-PreviewMovesForward-' + [guid]::NewGuid().ToString('N'))
    $origin = Join-Path $root 'origin'
    $clone = Join-Path $root 'clone'
    $savedGitDirectory = $env:GIT_DIR
    $env:GIT_DIR = $null
    $failed = 0
    try {
        New-Item -ItemType Directory -Path $origin -Force | Out-Null
        Invoke-SampleGit -C $origin init --quiet | Out-Null
        $older = New-SampleCommit $origin 'older'
        $middle = New-SampleCommit $origin 'middle'
        $newer = New-SampleCommit $origin 'newer'
        Invoke-SampleGit -C $origin branch history | Out-Null
        Invoke-SampleGit -C $origin checkout --quiet --orphan unrelated | Out-Null
        $unrelated = New-SampleCommit $origin 'unrelated'
        Invoke-SampleGit -C $origin tag preview $older | Out-Null
        Invoke-SampleGit clone --quiet $origin $clone | Out-Null

        # The clone saw the tag at the older commit; each case moves it on origin first.
        $cases = @(
            @{ Name = 'a newer commit'; Tag = $middle; Commit = $newer; Want = 'ok   preview moves forward' },
            @{ Name = 'the same commit'; Tag = $middle; Commit = $middle; Want = 'ok   preview is at' },
            @{ Name = 'an older commit, the tag moved since the clone'; Tag = $middle; Commit = $older; Want = 'FAIL preview is at' },
            @{ Name = 'an unrelated commit'; Tag = $middle; Commit = $unrelated; Want = 'FAIL preview is at' },
            @{ Name = 'a missing commit'; Tag = $middle; Commit = ('1' * 40); Want = 'FAIL commit' },
            @{ Name = 'a branch name for a commit'; Tag = $middle; Commit = 'history'; Want = "FAIL 'history' is not" },
            @{ Name = 'no commit given'; Tag = $middle; Commit = ''; Want = "FAIL '' is not" },
            @{ Name = 'a newer commit than an annotated tag'; Tag = $middle; Annotated = $true; Commit = $newer; Want = 'ok   preview moves forward' },
            @{ Name = 'an older commit than an annotated tag'; Tag = $middle; Annotated = $true; Commit = $older; Want = 'FAIL preview is at' },
            @{ Name = 'a tag that names no commit'; Tag = "$middle^{tree}"; Commit = $newer; Want = 'FAIL the preview tag does not name' },
            @{ Name = 'no preview tag on origin'; Tag = $null; Commit = $older; Want = 'ok   there is no preview tag' },
            @{ Name = 'an origin that does not answer'; Tag = $middle; NoOrigin = $true; Commit = $newer; Want = 'FAIL origin did not say' }
        )
        foreach ($case in $cases) {
            if (Invoke-SampleGit -C $origin tag --list preview) { Invoke-SampleGit -C $origin tag --delete preview | Out-Null }
            if ($case.Annotated) { Invoke-SampleGit -C $origin tag -a -m sample preview $case.Tag | Out-Null }
            elseif ($case.Tag) { Invoke-SampleGit -C $origin tag preview $case.Tag | Out-Null }
            if ($case.NoOrigin) { Invoke-SampleGit -C $clone remote set-url origin (Join-Path $root 'nowhere') | Out-Null }

            $lines = @(Test-PreviewMovesForward $clone $case.Commit)
            if ($lines.Count -eq 1 -and $lines[0].StartsWith($case.Want, [System.StringComparison]::Ordinal)) { Write-Host "pass $($case.Name)" }
            else {
                $failed++
                Write-Host "FAIL self-test case '$($case.Name)': expected one line starting '$($case.Want)', got:"
                $lines | ForEach-Object { Write-Host "       $_" }
            }
        }
    }
    finally {
        $env:GIT_DIR = $savedGitDirectory
        Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
    }
    if ($failed -gt 0) { Write-Host "$failed of $($cases.Count) self-test cases failed."; return 1 }
    Write-Host "All $($cases.Count) self-test cases passed."
    return 0
}

if ($SelfTest) { exit (Invoke-SelfTest) }

if (-not $Repository) { Write-Host 'FAIL give -Repository and -Commit (or -SelfTest)'; exit 1 }
$verdict = @(Test-PreviewMovesForward $Repository $Commit)
$verdict | ForEach-Object { Write-Host $_ }
if ($verdict.Count -ne 1 -or -not $verdict[0].StartsWith('ok ', [System.StringComparison]::Ordinal)) { exit 1 }
exit 0
