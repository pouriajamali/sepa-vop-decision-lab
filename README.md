# Verification of Payee Decision Lab

A payer edits a recipient and gets Close Match. A delayed Match then arrives for the previous recipient. This C#/.NET 10 lab shows why the payer still sees Close Match and what an arrival-only handler would show.

Author and maintainer · **Pouria Jamali**

## Quickstart

Use a .NET 10 SDK from the extracted project directory. The lab restores from the SDK and requires no NuGet feeds or live services.

```sh
dotnet test tests/VopLab.Tests.csproj -c Release
dotnet run --project src/VopLab.csproj -c Release -- run fixtures/late-revision.json
dotnet run --project src/VopLab.csproj -c Release -- matrix
dotnet run --project src/VopLab.csproj -c Release -- names fixtures/names/pairs.json
dotnet run --project src/VopLab.csproj -c Release -- demo fixtures vop-demo.html
```

Open `vop-demo.html` in a browser. Choose **Replay old Match** to deliver the stale response. The page steps through the same timeline emitted by the CLI. Use the scenario list to inspect timeouts, duplicate delivery, invalid response keys, No Match and Unavailable.

| Reference check | Expected |
| --- | --- |
| Active key | intent-42 / revision 2 / check-2 |
| Arriving response | Match / revision 1 / check-1 |
| Bound decision | Superseded revision / Close Match |
| Last arrival wins | Match |

[Fixture](fixtures/late-revision.json) · [Independent oracle](fixtures/late-revision.expected.json) · [Tests](tests/Program.cs) · [ADR](docs/adr-001-bind-response.md) · [EPC sources and scope](docs/sources.md)

The lab is a deterministic replay of a fictional responding PSP and payer view. It reports verification outcomes and never initiates or blocks a transfer.

## Select a future sample

Use `run fixtures/closed-account.json --policy preview-v2.0` after the CLI separator to see a closed-account detail from the future profile while the payer outcome remains Unavailable. `sample-v1.2` replays the December baseline behavior. Only `preview-v2.0` includes the future closed-account detail. The default is `sample-v1.1` even when a fixture date is after the planned transition.

| Name method on 12 synthetic pairs | False matches | False non-matches |
| --- | ---: | ---: |
| Ordinal exact | 1 | 6 |
| Folded with initials | 3 | 2 |

[Name-study method and limits](docs/name-study.md) · [Policy oracle](fixtures/policy.expected.json) · [Draft introduction and résumé line](docs/promotion.md)
