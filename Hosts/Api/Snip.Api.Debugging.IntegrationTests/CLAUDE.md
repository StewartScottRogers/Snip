# Snip.Api.Debugging.IntegrationTests

Managed debugging test of the packed `Snippy.Snip.Api` (ADR-0122, BL-269). Test A of two: the Native AOT
consumer (BL-267) is a separate project and this one never stands in for it.

- `PackedApi` packs `Hosts/Api/Snip.Api` twice (rebuild, then release.yml's pack command line, plus
  `-p:ContinuousIntegrationBuild=true` so PDBs carry the `/_/` root Source Link maps) into temp feeds, once per
  run; `PackageReaders` reads the packages with `System.Reflection.Metadata` (BCL only).
- `Consumer/*.txt` is the consumer app, copied to a temp folder by the test and built against a feed-only
  `NuGet.config`. They are `.txt` so nothing in the solution builds them or holds them to a production gate.
- Every test is `[TestCategory("Integration")]`. Packing rebuilds the Release outputs of the pack graph in
  this checkout with the CI path map on; a later local `-c Release` build recompiles them as needed.
- Live debugger breakpoints and stepping are BL-271 (manual), not tested here.
