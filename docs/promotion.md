# Draft introduction

## The bank says Match. Was that for the current recipient?

A payer edits a recipient while Verification of Payee is in progress. The revised request returns Close Match. Then an older Match appears. If the interface applies responses in arrival order, the old result displaces the check the payer needs.

The Verification of Payee Decision Lab reproduces this from synthetic fixtures. The requesting side checks the intent, recipient revision and correlation ID before publishing a result. Replay the old Match to see the current Close Match stay visible and the reason recorded in the audit log. The CLI and offline demo share one trace. Timeouts, duplicates and mismatched requests have their own fixtures.

### Proposed résumé line

Built a synthetic SEPA payee-verification simulator that prevents stale responses from overriding the current payment intent.
