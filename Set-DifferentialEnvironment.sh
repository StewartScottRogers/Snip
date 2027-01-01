#!/usr/bin/env bash
# Linux and macOS twin of Set-DifferentialEnvironment.ps1 (it also runs in Git Bash and MSYS2 on Windows).
#
# SYNOPSIS
# Points the differential tests at the pinned upstream binaries, for the calling shell, with no interaction.
#
# DESCRIPTION
# SOURCE it so the variables stay set in your shell: ". ./Set-DifferentialEnvironment.sh".
# Running it ("./Set-DifferentialEnvironment.sh") would set them in a child process that ends at once, so
# it refuses with a message and changes nothing. Errors are reported on stderr and the script RETURNS (it
# never calls exit, which would close your shell). It sets no shell option and leaves no variable or
# function behind but the variables below.
#
# For each upstream in UpstreamVersions.json it looks for the upstream's executable, runs its version
# option, and compares the version it reports with the pinned one. When they match it exports:
#
#   SNIP_UPSTREAM_FD       fd (fd, or fdfind as Debian and Ubuntu name it)
#   SNIP_UPSTREAM_RIPGREP  rg
#   SNIP_UPSTREAM_FZF      fzf
#   SNIP_UPSTREAM_DUFF     duff
#   SNIP_UPSTREAM_GDU      gdu (or gdu-go, as some distributions name it)
#   SNIP_UPSTREAM_EZA      eza
#   SNIP_UPSTREAM_EZA_GNU  eza-gnu, the glibc build of eza, on Linux x86_64 only (ADR-0572)
#   SNIP_UPSTREAM_BAT      bat (or batcat, as Debian and Ubuntu name it)
#   SNIP_UPSTREAM_CSVKIT   the directory holding csvkit's tools (csvcut, csvgrep, csvjson, ...), found by csvcut
#   SNIP_UPSTREAM_JQ       jq
#   SNIP_UPSTREAM_MILLER   mlr
#   SNIP_UPSTREAM_DIFFUTILS  GNU diff (diff), pinned under "oracles"
#
# Each holds an absolute path with forward slashes. A variable whose upstream is missing, or reports
# another version, is unset, so a differential test never compares Snip with the wrong release; such a
# test ends Inconclusive. It prints one line per upstream - found, wrong version or missing - and for each
# one not found at its pinned version, where that release is published. It installs and downloads nothing.
# The search order is --upstream-directory (when given), then every folder on PATH.
#
# OPTIONS
#   --upstream-directory <dir>   A folder holding the pinned upstream binaries, searched before PATH.
#                                Its csvkit tools may sit in it or in its "csvkit" subfolder, and diff
#                                in its "diffutils" subfolder.
#   --require-all                Return 1 when any upstream is missing or reports another version,
#                                after setting the rest.
#   -h, --help                   Print this help (the lines of this header) and return.
#
# EXAMPLE
#   . ./Set-DifferentialEnvironment.sh
#   . ./Set-DifferentialEnvironment.sh --upstream-directory "$HOME/snip-upstreams" --require-all

# Refuse politely when executed: a child process cannot set variables in the shell that started it.
# "return" only works in a sourced file, so the executed case, which has nothing to protect, uses exit.
if [ "${BASH_SOURCE[0]:-}" = "$0" ]; then
    echo "Set-DifferentialEnvironment.sh sets variables for your shell, so source it instead: . ./Set-DifferentialEnvironment.sh" >&2
    exit 1
fi

_sde_script="${BASH_SOURCE[0]}"

_sde_fail() { echo "Set-DifferentialEnvironment.sh: $*" >&2; }

# Prints the absolute path of an existing file or directory with forward slashes.
_sde_resolve() {
    local path="$1" dir base
    if [ -d "$path" ]; then dir="$path"; base=""; else dir="$(dirname "$path")"; base="/$(basename "$path")"; fi
    dir="$(cd "$dir" 2>/dev/null && pwd -P)" || return 1
    if command -v cygpath >/dev/null 2>&1; then dir="$(cygpath -m "$dir")"; fi
    [ "$dir" = "/" ] && dir=""
    echo "$dir$base"
}

# Prints the value of one field of one upstream in UpstreamVersions.json. The file is the repository's
# own, one field per line, so a line match is enough and no JSON tool is needed.
_sde_pin() {
    local file="$1" key="$2" field="$3"
    awk -v key="\"$key\"" -v field="\"$field\"" '
        index($0, key ":") && $0 ~ /\{[[:space:]]*$/ { inside = 1; next }
        inside && /^[[:space:]]*\}/ { exit }
        inside && index($0, field ":") { sub(/^[^:]*:[[:space:]]*"/, ""); sub(/".*$/, ""); print; exit }
    ' "$file"
}

# Prints, one per line, the folders to search: --upstream-directory first, then PATH.
_sde_folders() {
    local rest="${PATH:-}" entry
    if [ -n "$_sde_directory" ]; then echo "$_sde_directory"; echo "$_sde_directory/csvkit"; echo "$_sde_directory/diffutils"; fi
    while [ -n "$rest" ]; do
        entry="${rest%%:*}"
        if [ "$entry" = "$rest" ]; then rest=""; else rest="${rest#*:}"; fi
        [ -n "$entry" ] && echo "$entry"
    done
}

# Looks for one upstream and exports or unsets its variable. Arguments: key, variable, version option,
# 1 when the variable holds the folder rather than the executable, then the executable names.
# Returns 1 when the upstream is not at its pinned version.
_sde_locate() {
    local key="$1" variable="$2" option="$3" as_folder="$4" pins version repository wanted folder name candidate report first wrong="" found=""
    shift 4
    pins="$_sde_root/UpstreamVersions.json"
    version="$(_sde_pin "$pins" "$key" version)"
    repository="$(_sde_pin "$pins" "$key" repository)"
    if [ -z "$version" ]; then _sde_fail "UpstreamVersions.json pins no '$key'."; return 1; fi
    wanted="${version#v}"; wanted="${wanted#jq-}"

    while IFS= read -r folder; do
        for name in "$@"; do
            # Git Bash finds rg.exe as rg too, so the .exe name is tried only when the bare one is absent.
            candidate="$folder/$name"
            [ -f "$candidate" ] || candidate="$folder/$name.exe"
            if [ -f "$candidate" ] && [ -x "$candidate" ]; then
                report="$("$candidate" "$option" 2>&1)" || true
                # The pinned number as a whole token: 1.8.2 matches "jq-1.8.2" but not "1.8.20".
                if printf '%s\n' "$report" | grep -Eq "(^|[^0-9.])$(printf '%s' "$wanted" | sed 's/\./\\./g')([^0-9.]|$)"; then
                    found="$candidate"; break 2
                fi
                first="$(printf '%s\n' "$report" | head -n 1)"
                wrong="$wrong${wrong:+; }$candidate (${first:-no version report})"
            fi
        done
    done <<EOF
$(_sde_folders)
EOF

    if [ -n "$found" ]; then
        found="$(_sde_resolve "$found")" || { _sde_fail "cannot resolve '$found'."; return 1; }
        [ "$as_folder" = 1 ] && found="$(dirname "$found")"
        export "$variable=$found"
        printf 'found    %-8s %-9s %s=%s\n' "$key" "$version" "$variable" "$found"
        return 0
    fi

    unset "$variable"
    if [ -n "$wrong" ]; then
        printf 'wrong    %-8s %-9s %s unset: found only %s\n' "$key" "$version" "$variable" "$wrong"
    else
        printf 'missing  %-8s %-9s %s unset: no %s on PATH%s\n' "$key" "$version" "$variable" "$(printf '%s\n' "$@" | paste -sd '|' - | sed 's/|/ or /g')" "${_sde_directory:+ or in --upstream-directory}"
    fi
    if [ "$key" = diffutils ]; then
        printf '         install the pinned release from its pinned address with Get-UpstreamBinaries.ps1 and put it on PATH or in --upstream-directory\n'
    else
        printf '         install the pinned release from %s/releases/tag/%s and put it on PATH or in --upstream-directory\n' "$repository" "$version"
    fi
    return 1
}

_sde_main() {
    local require_all=0 failures=""
    _sde_directory=""
    while [ $# -gt 0 ]; do
        case "$1" in
            -h|--help) sed -n '2,/^$/p' "$_sde_script" | sed 's/^# \{0,1\}//'; return 0 ;;
            --require-all) require_all=1; shift ;;
            --upstream-directory)
                if [ $# -lt 2 ]; then _sde_fail "$1 needs a value."; return 1; fi
                if [ ! -d "$2" ]; then _sde_fail "the --upstream-directory '$2' does not exist."; return 1; fi
                _sde_directory="$(cd "$2" && pwd -P)"; shift 2 ;;
            *) _sde_fail "unknown option '$1'. Use --upstream-directory, --require-all or --help."; return 1 ;;
        esac
    done

    _sde_root="$(cd "$(dirname "$_sde_script")" && pwd -P)"
    if [ ! -f "$_sde_root/UpstreamVersions.json" ]; then _sde_fail "'$_sde_root/UpstreamVersions.json' does not exist."; return 1; fi

    _sde_locate fd      SNIP_UPSTREAM_FD      --version 0 fd fdfind  || failures="$failures fd"
    _sde_locate ripgrep SNIP_UPSTREAM_RIPGREP --version 0 rg         || failures="$failures ripgrep"
    _sde_locate fzf     SNIP_UPSTREAM_FZF     --version 0 fzf        || failures="$failures fzf"
    _sde_locate duff    SNIP_UPSTREAM_DUFF    -v        0 duff       || failures="$failures duff"
    _sde_locate gdu     SNIP_UPSTREAM_GDU     --version 0 gdu gdu-go || failures="$failures gdu"
    _sde_locate eza     SNIP_UPSTREAM_EZA     --version 0 eza        || failures="$failures eza"
    # The pinned Linux x86_64 eza is built with musl, which shows no time a file was made (ADR-0572).
    if [ "$(uname -sm)" = "Linux x86_64" ]; then
        _sde_locate eza SNIP_UPSTREAM_EZA_GNU --version 0 eza-gnu    || failures="$failures eza-gnu"
    fi
    _sde_locate bat     SNIP_UPSTREAM_BAT     --version 0 bat batcat || failures="$failures bat"
    _sde_locate csvkit  SNIP_UPSTREAM_CSVKIT  --version 1 csvcut     || failures="$failures csvkit"
    _sde_locate jq      SNIP_UPSTREAM_JQ      --version 0 jq         || failures="$failures jq"
    _sde_locate Miller  SNIP_UPSTREAM_MILLER  --version 0 mlr        || failures="$failures Miller"
    _sde_locate diffutils SNIP_UPSTREAM_DIFFUTILS --version 0 diff   || failures="$failures diffutils"

    if [ "$require_all" = 1 ] && [ -n "$failures" ]; then
        _sde_fail "not at the pinned version:$failures."
        return 1
    fi
    return 0
}

# Removes everything this script defined except the exported variables.
_sde_cleanup() {
    unset -f _sde_fail _sde_resolve _sde_pin _sde_folders _sde_locate _sde_main _sde_cleanup
    unset _sde_script _sde_root _sde_directory
}

if _sde_main "$@"; then _sde_cleanup; return 0; else _sde_cleanup; return 1; fi
