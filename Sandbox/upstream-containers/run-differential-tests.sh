#!/usr/bin/env bash
# Runs the csvkit and duff differential tests in the container upstream-tests.dockerfile builds, against the
# checkout mounted read-only at /checkout. It copies the checkout without build output, so nothing Linux
# builds lands in it, checks that both upstreams report their pinned versions, and runs both projects.
# Arguments, if any, go to both "dotnet test" runs, e.g. --filter "FullyQualifiedName~Csvcut".
# Exits 1 if a version is wrong, a test failed, or a test was skipped or Inconclusive.
set -uo pipefail

mkdir /work
tar -C /checkout --exclude=.git --exclude=.vs --exclude=bin --exclude=obj --exclude=TestResults -cf - . | tar -C /work -xf - || exit 1
cd /work

# It reports on all ten upstreams; only these two are in the image.
. ./Set-DifferentialEnvironment.sh > /tmp/upstreams.txt
grep -E "csvkit|duff" /tmp/upstreams.txt

if [ -z "${SNIP_UPSTREAM_CSVKIT:-}" ] || [ -z "${SNIP_UPSTREAM_DUFF:-}" ]; then
    echo 'csvkit or duff is not at the version UpstreamVersions.json pins.' >&2
    exit 1
fi

status=0
for area in Csvkit Duff; do
    log="/tmp/$area.log"
    dotnet test "Conformance/$area/Snip.Conformance.$area.IntegrationTests" "$@" 2>&1 | tee "$log" || status=1
    if grep -Eq 'Skipped: +[1-9]|skipped: +[1-9]' "$log"; then
        echo "$area: a test was skipped or Inconclusive." >&2
        status=1
    fi
done
exit "$status"
