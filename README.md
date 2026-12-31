# Verification of Payee Decision Lab

[Rollback replay · v1.3.0](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/tag/v1.3.0) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

<!-- portfolio-case-P3 -->
## VoP shadow rollout

When the payee is edited during a rollback, an older **Match** can arrive against a newer check. This offline C#/.NET 10 lab lets payments engineers replay the race and inspect which result reaches the payer.

[Rollback demo and upgrade guide](docs/shadow-rollout/README.md) · [Design decision](docs/shadow-rollout/ADR.md) · [Original shadow rollout case study](docs/shadow-rollout/ARTICLE.md)

Author and maintainer: [Pouria Jamali](https://github.com/pouriajamali).

[v1.3.0 source ZIP](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/download/v1.3.0/sepa-vop-decision-lab-v1.3.0-source.zip) · [SHA-256 checksum](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/download/v1.3.0/SHA256SUMS.txt) · [Archived v1.1.0 offline demo](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/download/v1.1.0/vop-demo.html)

![After replaying the old Match, the payer view still shows Close Match and the decision log flags a different payee revision. The arrival-only comparison shows Match.](docs/images/stale-response-replay.png)

## Replay the failure

Open the downloaded HTML file and choose **Replay old Match**. The synthetic responding payment service provider (PSP) delivers the earlier result after the newer check has completed.

| Reference event | Evidence |
| --- | --- |
| Current check completes | `intent-42 / revision 2 / check-2` yields **Close Match** and a registered name. |
| Earlier response arrives | `intent-42 / revision 1 / check-1` returns **Match**. |
| Payer view | **Close Match** stays visible. The trace records `supersededRevision`. |
| Arrival-only comparison | The visible result changes to **Match**. |

The payer view binds a response to the payment intent ID, the payee revision and the correlation ID. The test suite also covers timeout, duplicate delivery, mismatched keys and the distinct **No Match** and **Unavailable** outcomes. The HTML steps through the same trace emitted by the CLI.

[Scenario fixture](fixtures/late-revision.json) · [Independent expected result](fixtures/late-revision.expected.json) · [Executable tests](tests/Program.cs) · [Architecture decision](docs/adr-001-bind-response.md)

## Quickstart

Extract the `v1.3.0` source ZIP and run these commands from its root with the .NET 10 SDK. Restore uses only the SDK and requires no NuGet feeds.

```sh
dotnet test tests/VopLab.Tests.csproj -c Release
dotnet run --project src/VopLab.csproj -c Release -- rollback-replay fixtures/rollout/rollback-payee.json > rollback.json
dotnet run --project src/VopLab.csproj -c Release -- demo fixtures vop-demo.html
```

Open the generated `vop-demo.html` and find **Payee edit during policy rollback**. At 200 ms, revision 3 stays Pending after the Match for revision 1 arrives. Revision 3 reaches Match when its own reply arrives at 5,199 ms. The CLI exits `0` on a completed command, `1` on invalid input or file errors, and `2` on incorrect usage. The [upgrade guide](docs/shadow-rollout/README.md) gives the commands for checking both reports against independent expectations.

## Rulebook profiles and the name study

The December 2026 default is `sample-v1.1`. The interim `sample-v1.2` profile preserves the replay behavior. Select `preview-v2.0` explicitly to inspect two rulebook failure details, a closed account and an account outside VoP scope. Both still display **Unavailable**. The preview models those categories with local labels. The lab uses fictional data and has no live PSP integration, payment initiation or blocking.

```sh
dotnet run --project src/VopLab.csproj -c Release -- matrix
dotnet run --project src/VopLab.csproj -c Release -- run fixtures/closed-account.json --policy preview-v2.0
dotnet run --project src/VopLab.csproj -c Release -- names fixtures/names/pairs.json
```

| Method on 12 labelled synthetic name pairs | False matches | False non-matches |
| --- | ---: | ---: |
| Ordinal exact | 1 | 6 |
| Folded with initials | 3 | 2 |

The name study runs independently of the simulated PSP responses. The counts describe the fixture pairs.

[EPC sources and scope](docs/sources.md) · [Name-study method and limits](docs/name-study.md) · [Case study](docs/promotion.md)

## Feedback and security

Use [GitHub Issues](https://github.com/pouriajamali/sepa-vop-decision-lab/issues) for questions, non-security bugs and proposals to contribute. Include the release or commit, SDK version, a synthetic example, and the expected and observed result.

For security concerns, use private reporting through [GitHub Security Advisories](https://github.com/pouriajamali/sepa-vop-decision-lab/security/advisories). See [SECURITY.md](SECURITY.md) for scope and reporting steps.

## License and attribution

The original lab code and synthetic fixtures are available under the [MIT License](LICENSE), copyright © 2026 Pouria Jamali. This grant also covers that code and those fixtures in the archived releases. Include the copyright and permission notice from `LICENSE` when reusing them. The original `v1.1.0` ZIP has no bundled license notice. The `v1.1.1` ZIP includes it.

The screenshot comes from the lab's offline demo. The European Payments Council publishes the rulebooks and guidance linked in [EPC sources and scope](docs/sources.md). Those EPC publications retain their own terms and sit outside the project's MIT grant.
