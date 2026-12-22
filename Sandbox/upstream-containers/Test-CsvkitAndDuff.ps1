<#
.SYNOPSIS
    Runs the csvkit and duff differential tests against csvkit 2.2.0 and duff 0.5.2 in a Linux container.

.DESCRIPTION
    Neither upstream publishes a binary (ADR-0015), so elsewhere these tests end Inconclusive. This builds the
    image upstream-tests.dockerfile describes, mounts this checkout read-only and runs Conformance/Csvkit and
    Conformance/Duff on a copy of it inside the container, which is removed afterwards. It needs Docker with
    Linux containers, and the network for the first build and for NuGet. Exits 1 if a test failed, was
    skipped or ended Inconclusive. It proves nothing about csvkit on Windows.

.PARAMETER Filter
    A "dotnet test" filter given to both projects, e.g.
    "FullyQualifiedName~Csvcut". Default: every test.
#>
param([string]$Filter)

$ErrorActionPreference = 'Stop'
$image = 'snip-upstream-tests'
$checkout = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path

docker build -t $image -f (Join-Path $PSScriptRoot 'upstream-tests.dockerfile') $PSScriptRoot
if ($LASTEXITCODE -ne 0) { Write-Output 'The image did not build.'; exit 1 }

$testArguments = @()
if ($Filter) { $testArguments = '--filter', $Filter }
docker run --rm --init --mount "type=bind,source=$checkout,target=/checkout,readonly" $image @testArguments
exit $LASTEXITCODE
