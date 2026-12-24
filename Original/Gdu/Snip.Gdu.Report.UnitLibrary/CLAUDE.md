# Snip.Gdu.Report.UnitLibrary

Non-interactive output: text listings, the table of mounted disks and gdu's JSON export format. Part of the gdu port behind `snip disk`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Mounted disks (`Devices/`, ADR-0235)

- Ask only the mounts gdu asks, once each and in its order: a network mount that does not answer holds the run up. Never use `DriveInfo`, which asks more.
- `LibcMounts` holds the system calls and nothing else, as coverage cannot reach it; what they fill is decoded in tested classes.
- `OtherMountPointsBelow` tells what the scan of a chosen disk leaves out (ADR-0356). It asks no mount anything.
- macOS's answer is unmeasured: it follows gdu's source.
