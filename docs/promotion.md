# Draft introduction

## The bank says Match. Was that for the current recipient?

A payer edits a recipient while Verification of Payee is in progress. The revised request returns Close Match. Then an older Match appears. If the interface applies responses in arrival order, the old result displaces the check the payer needs.

The Verification of Payee Decision Lab reproduces this from synthetic fixtures. The requesting side checks the intent, recipient revision and correlation ID before publishing a result. Replay the old Match to see the current Close Match stay visible and the reason recorded in the audit log. The CLI and offline demo share one trace. Timeouts, duplicates and mismatched requests have their own fixtures.

The follow-up release replays the same race under three labelled laboratory profiles and adds a 12-case name study. Folding accents and accepting initials rejects fewer genuine synthetic pairs, but it also accepts more pairs that refer to different fictional identities. That trade-off is reported separately from the verification state machine.

[Public repository](https://github.com/pouriajamali/sepa-vop-decision-lab) · [Release and offline demo](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/tag/v1.1.0) · [Reference fixture](../fixtures/late-revision.json) · [Executable tests](../tests/Program.cs)

### Proposed résumé line

Built a synthetic C#/.NET 10 simulator for SEPA Verification of Payee (VoP) that prevents stale responses from overwriting the current payment intent’s verification result.
