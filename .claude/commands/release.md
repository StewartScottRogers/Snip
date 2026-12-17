---
description: Propose the next Semantic Versioning number from the commits and, once Stewart confirms it, push the v* tag that makes the release.
---
Delegate to the `github-operator` subagent. Arguments: **$ARGUMENTS**

1. Orient, and find the last `v*` tag (ignore `preview`, the rolling pre-release).
2. List the commits on `master` since that tag, grouped by Conventional Commit type.
3. Propose the next version: `feat` means minor, `fix` means patch, a `!` or
   `BREAKING CHANGE` means major. Show the arithmetic. Before 1.0, or while most commands are
   not yet ported, propose a pre-release such as `v0.1.0-preview.1` (a hyphen makes the GitHub
   release a pre-release and the NuGet packages prerelease).
4. Propose the tag. It is always `vX.Y.Z` or `vX.Y.Z-<label>.N`: `.github/workflows/release.yml`
   runs only on tags matching `v*`, so a `snip/vX.Y.Z` tag would publish nothing.
5. **Wait for Stewart to confirm the version.** A numbered tag publishes all 15 packages to
   nuget.org, and nuget.org never lets a version be reused.
6. Then tag `origin/master`'s commit and push the tag:
   `git tag -a vX.Y.Z origin/master -m "vX.Y.Z"` and `git push origin vX.Y.Z`.
   Never create a GitHub release first, draft or not: the workflow keeps an existing release as
   it is and would attach no binaries, SHA256SUMS or resources.json to it. The workflow makes
   the release (with generated notes) and pushes the packages.
7. Watch the `Release` run for the tag to the end (`gh run watch`). Report its result, the
   release URL, and whether https://www.nuget.org/packages/Snippy.Snip lists the version
   (indexing can take about 15 minutes). If the nuget.org push failed, say why from the log;
   a rerun of the failed job is safe (the release is kept and `--skip-duplicate` skips
   packages already up).

Never tag without Stewart's confirmation of the exact version.

End with the Did / Result / Needs you block.
