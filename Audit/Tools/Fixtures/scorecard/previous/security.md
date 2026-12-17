Fixture reply.

```json
{ "auditor": "security", "commit": "abc1234", "fingerprint": "f", "findings": [ { "key": "security:Snip.Jq.Parser.UnitLibrary/JqParser.cs:Verify:timing-leak", "title": "SequenceEqual on the MAC", "severity": "High", "location": "Snip.Jq.Parser.UnitLibrary/JqParser.cs:40", "evidence": "SequenceEqual", "reproduction": { "command": "x", "expected": "e", "actual": "a" } } ], "reaudits": [  ], "metrics": { "method.hostileProbes": 2, "method.riskSitesRead": 12 } }
```
