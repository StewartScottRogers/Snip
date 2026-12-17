Fixture reply from the conformance auditor.

```json
{ "auditor": "conformance", "commit": "abc1234", "fingerprint": "f", "findings": [ { "key": "conformance:--strip:refused-option", "title": "--strip refused", "severity": "Medium", "location": "Snip.Cli.UnitLibrary/CommandLineOptionTable.cs:1", "evidence": "refused again", "reproduction": { "command": "Write-Output x", "expected": "e", "actual": "a" } } ], "reaudits": [], "metrics": {} }
```
