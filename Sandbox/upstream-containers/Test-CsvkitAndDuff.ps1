<#
.SYNOPSIS
    Runs the csvkit and duff differential tests against csvkit 2.2.0 and duff 0.5.2 in a Linux container.

.DESCRIPTION
    Neither upstream publishes a binary (ADR-0015), so elsewhere these tests end Inconclusive. This builds the
    image upstream-tests.dockerfile describes, mounts this checkout read-only and runs Conformance/Csvkit and
    Conformance/Duff on a copy of it inside the container, which is removed afterwards. It needs Docker with
    Linux containers, and the network for the first build and for NuGet. Exits 1 if a test failed, was
    skipped or ended Inconclusive, or if no test ran. It proves nothing about csvkit on Windows.

.PARAMETER Filter
    A "dotnet test" filter given to both projects, e.g.
    "FullyQualifiedName~Csvcut". It may match no test in one of them. Default, or empty: every test.
#>
param([string]$Filter)

$ErrorActionPreference = 'Stop'
$image = 'snip-upstream-tests'
$checkout = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path

# The container runs the image by its ID: another checkout's run may move the tag at any time.
$imageIdFile = [IO.Path]::GetTempFileName()
try {
    docker build -t $image --iidfile $imageIdFile -f (Join-Path $PSScriptRoot 'upstream-tests.dockerfile') $PSScriptRoot
    if ($LASTEXITCODE -ne 0) { Write-Output 'The image did not build.'; exit 1 }
    $imageId = [IO.File]::ReadAllText($imageIdFile).Trim()
}
finally { Remove-Item -LiteralPath $imageIdFile -ErrorAction SilentlyContinue }

# The filter travels in an environment variable, because Windows PowerShell breaks an argument that holds quotes.
$callersFilter = $env:SNIP_TEST_FILTER
try {
    $env:SNIP_TEST_FILTER = $Filter
    docker run --rm --init --env SNIP_TEST_FILTER --mount "type=bind,source=$checkout,target=/checkout,readonly" $imageId
    exit $LASTEXITCODE
}
finally { $env:SNIP_TEST_FILTER = $callersFilter }
