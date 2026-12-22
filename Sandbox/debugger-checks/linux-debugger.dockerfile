# The debuggers Test-LinuxDebugging.sh drives: gdb, lldb and .NET's SOS extension for lldb.
# From the repository root:
#   docker build -t snip-debugger-check -f Sandbox/debugger-checks/linux-debugger.dockerfile Sandbox/debugger-checks
#   docker run --rm --cap-add=SYS_PTRACE snip-debugger-check v0.1.0-preview.2
FROM mcr.microsoft.com/dotnet/sdk:10.0
RUN apt-get update \
    && apt-get install -y --no-install-recommends binutils curl gdb lldb unzip \
    && rm -rf /var/lib/apt/lists/*
RUN dotnet tool install --tool-path /tools dotnet-sos && /tools/dotnet-sos install
COPY Test-LinuxDebugging.sh /Test-LinuxDebugging.sh
ENTRYPOINT ["bash", "/Test-LinuxDebugging.sh"]
