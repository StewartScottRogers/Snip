#!/usr/bin/env bash
# Runs the csvkit and duff differential tests in the container upstream-tests.dockerfile builds, against the
# checkout mounted read-only at /checkout. It copies the checkout without build output, so nothing Linux
# builds lands in it, checks that both upstreams report their pinned versions, and runs both projects.
# SNIP_TEST_FILTER, if set and not empty, is the "dotnet test" filter for both runs, e.g. FullyQualifiedName~Csvcut.
# It may match no test in one project. It takes no arguments.
# Exits 1 if a version is wrong, a test failed, a test was skipped or Inconclusive, or no test ran.
set -uo pipefail

mkdir /work
tar -C /checkout --exclude=.git --exclude=.vs --exclude=bin --exclude=obj --exclude=TestResults -cf - . | tar -C /work -xf - || exit 1
cd /work

# It reports on all ten upstreams; only these two are in the image. A sourced script given no arguments sees
# this script's own, so this script must be started without any.
if ! . ./Set-DifferentialEnvironment.sh > /tmp/upstreams.txt; then
    echo 'Set-DifferentialEnvironment.sh failed, so the versions of csvkit and duff were not checked.' >&2
    exit 1
fi
grep -E "csvkit|duff" /tmp/upstreams.txt

if [ -z "${SNIP_UPSTREAM_CSVKIT:-}" ] || [ -z "${SNIP_UPSTREAM_DUFF:-}" ]; then
    echo 'csvkit or duff is not at the version UpstreamVersions.json pins.' >&2
    exit 1
fi

# One argument with "=", so a filter that starts with a dash is not read as an option. dotnet test passes it on
# through MSBuild, which splits at a quote and reads %xx as a character, so both are escaped.
filter=()
if [ -n "${SNIP_TEST_FILTER:-}" ]; then
    escaped="${SNIP_TEST_FILTER//%/%25}"
    filter=("--filter=${escaped//\"/%22}")
fi

status=0
ran=0
for area in Csvkit Duff; do
    log="/tmp/$area.log"
    dotnet test "Conformance/$area/Snip.Conformance.$area.IntegrationTests" "${filter[@]}" 2>&1 | tee "$log" || status=1
    if grep -Eq 'Skipped: +[1-9]|skipped: +[1-9]' "$log"; then
        echo "$area: a test was skipped or Inconclusive." >&2
        status=1
    fi
    if grep -Eq 'Total: +[1-9]' "$log"; then
        ran=1
    elif [ "${#filter[@]}" -eq 0 ]; then
        echo "$area: no test ran." >&2
        status=1
    fi
done
if [ "$ran" -eq 0 ]; then
    echo 'No test ran in either project.' >&2
    status=1
fi
exit "$status"
