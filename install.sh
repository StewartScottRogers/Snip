#!/bin/sh
# Installs snip, Snip's command-line tool, on Linux or macOS from its GitHub release.
#
#   curl -fsSL https://raw.githubusercontent.com/StewartScottRogers/Snip/master/install.sh | sh
#
# Environment:
#   SNIP_VERSION      release tag to install, e.g. v0.1.0 (default: preview, the latest
#                     build of master)
#   SNIP_INSTALL_DIR  where the binary goes (default: $HOME/.snip/bin)
#
# Snip is still being ported: `snip --help` and `snip --version` work, and every subcommand
# answers "not yet ported" and exits 2. See DOWNLOAD.md.
set -eu

repo="StewartScottRogers/Snip"
version="${SNIP_VERSION:-preview}"
dir="${SNIP_INSTALL_DIR:-$HOME/.snip/bin}"

case "$(uname -s)" in
  Linux)  os=linux ;;
  Darwin) os=osx ;;
  *) echo "install.sh: unsupported operating system $(uname -s); see DOWNLOAD.md" >&2; exit 1 ;;
esac
case "$(uname -m)" in
  x86_64|amd64)  arch=x64 ;;
  aarch64|arm64) arch=arm64 ;;
  *) echo "install.sh: unsupported processor $(uname -m); see DOWNLOAD.md" >&2; exit 1 ;;
esac
package="snip-$os-$arch.tar.gz"

fetch() {
  if command -v curl >/dev/null 2>&1; then curl -fsSL -o "$2" "$1"
  elif command -v wget >/dev/null 2>&1; then wget -qO "$2" "$1"
  else echo "install.sh: needs curl or wget to download" >&2; exit 1
  fi
}

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT

base="https://github.com/$repo/releases/download/$version"

echo "Downloading $package ($version)"
if ! fetch "$base/$package" "$tmp/$package"; then
  echo "install.sh: could not download $package from $version" >&2
  if [ "$os" = osx ]; then
    echo "The latest build sometimes lacks a macOS file; see https://github.com/$repo/releases/tag/$version" >&2
  fi
  exit 1
fi
fetch "$base/SHA256SUMS" "$tmp/SHA256SUMS"

expected="$(grep " \*\{0,1\}$package\$" "$tmp/SHA256SUMS" | cut -d' ' -f1)"
if command -v sha256sum >/dev/null 2>&1; then
  actual="$(sha256sum "$tmp/$package" | cut -d' ' -f1)"
else
  actual="$(shasum -a 256 "$tmp/$package" | cut -d' ' -f1)"
fi
if [ -z "$expected" ] || [ "$expected" != "$actual" ]; then
  echo "install.sh: checksum mismatch for $package" >&2
  exit 1
fi

tar -xzf "$tmp/$package" -C "$tmp" snip
mkdir -p "$dir"
mv "$tmp/snip" "$dir/snip"
chmod 755 "$dir/snip"

echo "Installed $dir/snip"
case ":$PATH:" in
  *":$dir:"*) ;;
  *) echo "To run it as snip, add this to your shell profile:"
     echo "  export PATH=\"$dir:\$PATH\"" ;;
esac
echo 'The subcommands are not yet ported: each answers "not yet ported" and exits 2. Try: snip --help'
