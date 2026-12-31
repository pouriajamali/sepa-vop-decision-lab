# Verification of Payee shadow rollout

[Pouria Jamali](https://github.com/pouriajamali) · Offline replay with pinned policies

## Upgrade to v1.3.0

Extract the [v1.3.0 source ZIP](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/tag/v1.3.0) into a fresh directory. From its root, build with the .NET 10 SDK and run the replay. The `rollback-replay` command takes its own fixture format. The `run` and `shadow-rollout` commands still take regular scenario fixtures.

```sh
dotnet test tests/VopLab.Tests.csproj -c Release
dotnet src/bin/Release/net10.0/VopLab.dll rollback-replay fixtures/rollout/rollback-payee.json > rollback.json
dotnet src/bin/Release/net10.0/VopLab.dll demo fixtures vop-demo.html
python -B fixtures/rollout/verify-rollback.py src/bin/Release/net10.0/VopLab.dll
```

Python 3 is required for the independent verifier. The HTML replay and JSON report both use the same fixture. The JSON contains the primary assignment schedule and separate `primary` and `shadow` timelines. Add `--primary-only` to run the same schedule without calculating the shadow lane.

| Logical time | Request or delivery | Primary result |
| --- | --- | --- |
| 0 ms | Start revision 1 for the original payee under v1.1 | Its own reply yields Match |
| 100 ms | Start revision 2 for the edited payee under preview v2.0 | Its own reply yields Close Match and the retry is a duplicate |
| 200 ms | Observe revision 2, roll back assignments to v1.1, and start revision 3 with the original payee label | Revision 2 is still pinned to preview at its last observation. Revision 3 starts Pending under v1.1. |
| 200–203 ms | Deliver revision 1's Match twice, then try a wrong correlation and a mismatched reply origin | Revision 3 stays Pending |
| 5,199 ms | Deliver revision 3's own reply at age 4,999 ms | Match |
| 5,310 ms | Deliver a closed-account response after rollback | Unavailable in both lanes. Only shadow has the closed-account detail. |
| 10,400 ms | Deliver revision 5's own reply at age 5,000 ms | Timeout, then reject the late Match |

Events with the same time execute in fixture order. A schedule change applies on the first new request at or after its timestamp. Each reply comes from a synthetic outbox keyed by its originating request. When a fixture changes the presented key, the runner still knows the origin. That provenance comes from the simulator's own memory. This is a deterministic replay using a virtual clock and fictional fixtures. It exercises request binding and policy isolation in one in-process session. Live messaging, concurrent processes, network-side provenance and production compliance are outside its scope.

[Rollback fixture](../../fixtures/rollout/rollback-payee.json) · [Independent verifier](../../fixtures/rollout/verify-rollback.py)

## Promotion gate from v1.2.0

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
