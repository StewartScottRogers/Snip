---
id: BL-248
title: Add Miller's bytes value kind to Snip.Miller.Records
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValueKind.cs, Original/Miller/Snip.Miller.Records.UnitTests/MillerValueTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-248 — Add Miller's bytes value kind to Snip.Miller.Records

## Goal

Snip.Miller.Records has Miller's bytes value kind, so bytes("abc") can be held, typed and printed as mlr 6.24.0 does.

## Context

Found by BL-192. Miller's MT_BYTES (pkg/mlrval) is made by bytes(), base64_decode and friends; typeof gives "bytes", print shows the bytes as lowercase hex (bytes("abc") prints 616263, bytes("") prints nothing but is still typed bytes), JSON writes the hex quoted. Records changes reach every Miller lane: keep the change additive (a new MillerValueKind member at the end, a FromBytes factory, a BytesValue accessor). Measure with mlr -n put 'end{print typeof(...); print ...}'.

## Acceptance criteria

- [x] MillerValueKind has Bytes, MillerValue.FromBytes(byte[]) makes one, BytesValue reads it, TypeName is "bytes" and OutputText is the lowercase hex measured from mlr 6.24.0.
- [x] Unit tests cover the factory, accessor, type name, output text (including empty bytes) and DeepCopy; dotnet build is clean and the fast tests are green.

## Notes

- 2026-12-18: Measured mlr 6.24.0: typeof(bytes("abc")) is bytes, print bytes("abc") is 616263, bytes("A\xff") 41ff, print bytes("") an empty line typed bytes; --ojson writes the hex quoted ("6869", ""). Bytes is appended last to MillerValueKind; FromBytes copies its input and precomputes the hex (Convert.ToHexStringLower), BytesValue is a ReadOnlyMemory<byte>, DeepCopy shares the immutable value. No switch elsewhere became non-exhaustive (solution builds clean). Not measured here: "."-concatenation of bytes gives (error) in mlr; that belongs to BL-249.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: cf50dbbe 4997dd1e.
- 2026-12-18: Doing -> Done. MillerValue.FromBytes makes a bytes value: typeof bytes, prints lowercase hex (616263 for abc) as mlr 6.24.0
