# Keep the customer path authoritative during VoP shadowing

**Decision.** Consider a direct toggle, a logging-only run without version binding, or a dual evaluation with archived input and pinned policy. Choose versioned dual evaluation. Keep the current result visible during shadow evaluation. Persist the selected profile, input evidence digest and observed decision in the demo report.

**Stop and resume.** Hold promotion for an active baseline mismatch, a candidate changing the broad outcome, an unreviewed diff, or a date before 28 November 2027. The simulated release decision records review of the exact diff digest. A qualified new version can be selected for later requests only. Rollback selects the prior version for later requests and replay uses each earlier assignment’s bound profile.

**Ownership.** The Tech Lead decides readiness. The simulated Payments Policy reviewer approves the precise divergence. The implementer owns fixtures and reproducible checks. This exercise uses rulebook concepts and does not prescribe a PSP API.
