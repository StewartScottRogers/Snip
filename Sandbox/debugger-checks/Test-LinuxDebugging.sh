#!/usr/bin/env bash
# Checks that a published Snip release can be debugged on Linux x64, in the container
# linux-debugger.dockerfile builds. It downloads the release's own files, verifies them against
# SHA256SUMS, then drives real debuggers:
#   native   gdb and lldb stop in SnipCli.Run of the native AOT snip, with source lines,
#            stepping and disassembly from snip.dbg;
#   managed  lldb with SOS stops in SnipClient.RunAsync of the Snippy.Snip.Api package, with
#            source lines and disassembly from the .snupkg.
# Prints one line per check and exits 1 if any failed, after printing the transcripts.
# Usage: Test-LinuxDebugging.sh <release tag, e.g. v0.1.0-preview.2>
set -euo pipefail

tag="${1:?usage: Test-LinuxDebugging.sh <release tag>}"
version="${tag#v}"
work="$(mktemp -d)"
base="https://github.com/StewartScottRogers/Snip/releases/download/$tag"
failures=0

check() { # name, file, extended regular expression the file must match
    if grep -Eq -- "$3" "$2"; then echo "PASS  $1"; else echo "FAIL  $1"; failures=$((failures + 1)); fi
}

mkdir -p "$work"/{release,native,feed,symbols,consumer,out,tree}
touch "$work/tree/a.txt"
cd "$work/release"
for file in SHA256SUMS snip-linux-x64.tar.gz snip-linux-x64-symbols.tar.gz \
    "Snippy.Snip.Api.$version.nupkg" "Snippy.Snip.Api.$version.snupkg"; do
    curl -sSfLO "$base/$file" &
done
wait
[ "$(ls | wc -l)" -eq 5 ] || { echo "FAIL  download $tag"; exit 1; }
sha256sum --quiet --ignore-missing -c SHA256SUMS
tar xzf snip-linux-x64.tar.gz -C "$work/native"
tar xzf snip-linux-x64-symbols.tar.gz -C "$work/native"
cp ./*.nupkg "$work/feed"
unzip -q ./*.snupkg -d "$work/symbols"

cat > "$work/gdb.cmds" <<GDB
set pagination off
set debuginfod enabled off
info functions SnipCli__Run\$
break Snip_Cli_UnitLibrary_Snip_Cli_SnipCli__Run
run find -e txt . $work/tree
backtrace 3
x/12i \$pc
next
info line
delete
continue
GDB

# lldb turns address randomisation off by default, which a container's seccomp profile refuses.
cat > "$work/lldb.cmds" <<LLDB
settings set target.disable-aslr false
target create $work/native/snip
image lookup -r -n SnipCli__Run\$
breakpoint set -n Snip_Cli_UnitLibrary_Snip_Cli_SnipCli__Run
process launch -- find -e txt . $work/tree
thread backtrace -c 3
disassemble -c 12
next
frame info
breakpoint delete -f
continue
quit
LLDB

# Breakpoints in JIT-compiled code need W^X off: with it on, lldb cannot write to the code page.
cat > "$work/sos.cmds" <<SOS
settings set target.disable-aslr false
settings set target.env-vars DOTNET_EnableWriteXorExecute=0 DOTNET_TieredCompilation=0
bpmd Snip.Api.UnitLibrary.dll Snip.Api.SnipClient.RunAsync
process launch -- $work/out/Consumer.dll $work/tree
clrstack
clru \$pc
bpmd -clearall
continue
quit
SOS

cat > "$work/consumer/NuGet.config" <<XML
<configuration><packageSources><clear /><add key="release" value="$work/feed" /></packageSources></configuration>
XML
cat > "$work/consumer/Consumer.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings></PropertyGroup>
  <ItemGroup><PackageReference Include="Snippy.Snip.Api" Version="$version" /></ItemGroup>
</Project>
XML
cat > "$work/consumer/Program.cs" <<'CS'
using Snip.Api;

SnipResult result = await SnipClients.CreateDefault().RunAsync(["find", "-e", "txt", ".", args[0]]);
Console.WriteLine($"EXIT:{result.ExitCode}");
CS

native_gdb() { timeout 60 gdb -batch -x "$work/gdb.cmds" "$work/native/snip" > "$work/gdb.txt" 2>&1 || true; }
native_lldb() { timeout 60 lldb --no-lldbinit -b -s "$work/lldb.cmds" > "$work/lldb.txt" 2>&1 || true; }
managed_lldb() {
    {
        dotnet build "$work/consumer" -o "$work/out" -v q -nologo
        find "$work/symbols" -name '*.pdb' -exec cp {} "$work/out/" \;
        timeout 100 lldb -b -s "$work/sos.cmds" "$(readlink -f "$(command -v dotnet)")"
    } > "$work/managed.txt" 2>&1 || true
}
native_gdb & native_lldb & managed_lldb & wait

build_id() { readelf -n "$1" 2>/dev/null | sed -n 's/.*Build ID: //p'; }
echo "$(build_id "$work/native/snip") $(build_id "$work/native/snip.dbg")" > "$work/ids.txt"

check 'native: snip and snip.dbg have the same build ID' "$work/ids.txt" '^([0-9a-f]{40}) \1$'
check 'native gdb: finds the Snip function' "$work/gdb.txt" 'int Snip_Cli_UnitLibrary_Snip_Cli_SnipCli__Run\('
check 'native gdb: breakpoint hits, with its source line' "$work/gdb.txt" 'hit Breakpoint 1, .*SnipCli\.cs:[0-9]+'
check 'native gdb: disassembles the function' "$work/gdb.txt" '=> 0x[0-9a-f]+ <Snip_Cli_UnitLibrary_Snip_Cli_SnipCli__Run'
check 'native gdb: steps to a source line' "$work/gdb.txt" '^Line [0-9]+ of ".*SnipCli\.cs"'
check 'native gdb: runs on to a normal exit' "$work/gdb.txt" 'exited normally'
check 'native lldb: image lookup finds the Snip function' "$work/lldb.txt" 'Summary: snip`.*SnipCli__Run at SnipCli\.cs:[0-9]+'
check 'native lldb: breakpoint hits' "$work/lldb.txt" 'stop reason = breakpoint 1\.1'
check 'native lldb: disassembles the function' "$work/lldb.txt" '<\+0>: +pushq'
check 'native lldb: steps to a source line' "$work/lldb.txt" 'stop reason = step over'
check 'native lldb: runs on to exit 0' "$work/lldb.txt" 'exited with status = 0'
check 'managed lldb: breakpoint hits' "$work/managed.txt" 'stop reason = breakpoint'
check 'managed lldb: the stack names the source line' "$work/managed.txt" 'SnipClient\.RunAsync\(.*SnipClient\.cs @ [0-9]+\]'
check 'managed lldb: disassembles the method by source line' "$work/managed.txt" '^>>> [0-9a-f]+ '
check 'managed lldb: runs on to exit 0' "$work/managed.txt" '^EXIT:0'

if [ "$failures" -gt 0 ]; then
    tail -n +1 "$work"/{ids,gdb,lldb,managed}.txt
    exit 1
fi
