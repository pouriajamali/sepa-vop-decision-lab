# When Is the New Payee Verification Policy Ready to Go Live?

I replayed a request for a closed synthetic account. The active policy said it could not complete verification. The shadow policy reached the same broad result and added a closed-account detail. I left the active response visible. The difference belonged in a review record until we decided whether it should be introduced with a later policy version.

The published EPC version 2.0 rulebook lists closed accounts among the more specific verification-not-possible reasons under AT-R012. It puts the new version into effect on 28 November 2027. I modeled that rulebook concept and date using the existing lab fixture. I did not infer an API field or network code. [EPC VoP 2.0 rulebook](https://www.europeanpaymentscouncil.eu/document-library/rulebooks/verification-payee-scheme-rulebook-version-v20)

| Path | Outcome | Detail |
| --- | --- | --- |
| Current, v1.1 | Unavailable | Verification could not be completed |
| Shadow, v2.0 | Unavailable | Closed account |
| Visible during comparison | Unavailable | Current-policy notice |

I bound both evaluations to the same input digest. The diff includes the two versions and the old and new reasons. The simulated release gate holds when the current policy misses its expected behavior, a candidate changes the broad outcome, the difference lacks its exact review digest, or the formal date is still ahead. There is no conversion from unavailability to Match in this case.

I tested the comparison against the existing active and preview execution commands. I also exercised the unreviewed, early and active-regression holds. After the date and review conditions were satisfied in the simulation, I assigned the selected policy to an example request. I then rolled later assignments back to baseline. The earlier result reproduced from its captured input and pinned version. This is a rulebook-level release exercise. It does not deploy a policy to a PSP or establish readiness for real payment traffic.

The [shadow rollout demo](README.md) extends [Verification of Payee Decision Lab v1.1.1](https://github.com/pouriajamali/sepa-vop-decision-lab/releases/tag/v1.1.1).
