# Verification of Payee Decision Lab

[Shadow rollout · v1.2.0](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/tag/v1.2.0) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

<!-- portfolio-case-P3 -->
## VoP shadow rollout

One request → active result and shadow diff → reviewed future assignment.

[Offline demo and local checks](docs/shadow-rollout/README.md) · [Design decision](docs/shadow-rollout/ADR.md) · [Case study](docs/shadow-rollout/ARTICLE.md)

Author and maintainer: [Pouria Jamali](https://github.com/pouriajamali).

A payer corrects a recipient and gets **Close Match**. A delayed **Match** for the previous recipient then arrives. This offline C#/.NET 10 lab replays both responses and shows which result reaches the payer.

**Author and maintainer** · Pouria Jamali

[Download the offline demo (v1.1.0)](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/download/v1.1.0/vop-demo.html) · [Source release v1.1.1](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/tag/v1.1.1) · [Source ZIP](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/download/v1.1.1/sepa-vop-decision-lab-v1.1.1-source.zip) · [SHA-256 checksum](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/download/v1.1.1/SHA256SUMS.txt) · [Reference JSON result (v1.1.0)](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/download/v1.1.0/result.json)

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

Extract the licensed `v1.1.1` source ZIP and run these commands in its root with the .NET 10 SDK. This source release adds the license and security policy and carries the `v1.1.0` simulator code and fixtures. Restore uses only the SDK and requires no NuGet feeds.

```sh
dotnet test tests/VopLab.Tests.csproj -c Release
dotnet run --project src/VopLab.csproj -c Release -- run fixtures/late-revision.json
dotnet run --project src/VopLab.csproj -c Release -- demo fixtures vop-demo.html
```

Open the generated `vop-demo.html` in a browser. The test command runs 84 checks. The CLI exits `0` on a completed command, `1` on invalid input or file errors, and `2` on incorrect usage. Verification outcomes are recorded in JSON.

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
