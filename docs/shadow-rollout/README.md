# Verification of Payee shadow rollout

Pouria Jamali · Offline replay with pinned policies

| Policy | Internal detail | Visible in the shadow run |
| --- | --- | --- |
| Active sample v1.1 | VerificationNotPossible | Unavailable |
| Shadow preview v2.0 | Closed account | Active result remains Unavailable |

From the repository root with .NET 10.0.303 and Python 3.13:

```pwsh
dotnet run --project tests/VopLab.Tests.csproj -c Release -p:NuGetAudit=false -- fixtures
dotnet src/bin/Release/net10.0/VopLab.dll shadow-rollout fixtures/closed-account.json
python -B fixtures/rollout/verify.py src/bin/Release/net10.0/VopLab.dll
```

Exit 0 means a shadow report was produced. Promotion readiness and any hold are report fields. The simulation may assign the future policy only after the published date and reviewed evidence; rollback changes subsequent assignment only. [Input](../../fixtures/closed-account.json) · [ADR](ADR.md) · [Article](ARTICLE.md)
