# Sources and scope

EPC published the v1.1 rulebook on 16 March 2026, effective 20 September 2026. Sections 3.2.1 and 3.3.2 cover the response categories, deadline and late-response handling. Close Match includes the registered name. The UI labels a failed check Unavailable and gives a separate message from No Match. The payment decision stays outside the lab. The laboratory's identifiers, binding, fixture clock, exact-boundary convention and UI strings are application choices.

- [EPC218-23 v1.1 rulebook and effective date](https://www.europeanpaymentscouncil.eu/document-library/rulebooks/verification-payee-scheme-rulebook-0)
- [EPC rulebook FAQs](https://www.europeanpaymentscouncil.eu/faq/verification-payee-scheme/rulebook)
- [EPC v1.2 and v2.0 timetable](https://www.europeanpaymentscouncil.eu/news-insights/news/epc-publishes-versions-12-and-20-verification-payee-scheme-rulebook)

The simulator uses fictional payees, in-memory event replay and a fixture-backed responder. Its messages describe verification outcomes. It has no payment initiation, blocking, authenticated transport or scheme certification capabilities. EPC publications are linked and attributed to the European Payments Council.

## Future profiles

| Lab policy | EPC Rulebook | Effective date | Scope |
| --- | --- | --- | --- |
| `sample-v1.1` | 1.1 | 2026-09-20 | December 2026 baseline and default replay |
| `sample-v1.2` | 1.2 | 2027-05-16 | Interim profile. EPC describes broader scheme and currency scope with no change to the verification flow modelled here. |
| `preview-v2.0` | 2.0 | 2027-11-28 | Explicit opt-in. Adds two sample categories from §3.7.1, AT-R012. |

The matrix records published effective dates for reference. A chosen lab profile stays fixed during replay, regardless of the virtual date. Section 3.3.2 in both v1.1 and v2.0 provides for communicating known PSP failure reasons. All current lab profiles display known causes such as a verification outage. In the future preview, the synthetic responding PSP adds a reason detail for a closed account or an account outside VoP scope, two categories listed under v2.0 AT-R012. AT-R012 leaves the presentation of these details to the requesting PSP. The lab elects to display both separately while keeping the payer outcome Unavailable. Local timeouts have no PSP detail. The JSON labels are local. EPC announced supporting v2.0 API specifications for February 2027. The preview models the published rulebook behavior without assigning EPC wire codes or implementing the API, security framework, directory or inquiry process.

- [EPC218-23 v1.2 rulebook](https://www.europeanpaymentscouncil.eu/sites/default/files/kb/file/2026-11/EPC218-23%20v1.2%20Verification%20Of%20Payee%20Scheme%20Rulebook%20.pdf)
- [EPC218-23 v2.0 rulebook and AT-R012](https://www.europeanpaymentscouncil.eu/document-library/rulebooks/verification-payee-scheme-rulebook-version-v20)
- [EPC288-23 v2.0 matching recommendations](https://www.europeanpaymentscouncil.eu/document-library/guidance-documents/epc-recommendations-matching-processes-under-vop-scheme)

The name study compares two local acceptance heuristics against 12 fictional identity labels. Name acceptance is binary in this study and never changes PSP responses. Error counts describe only these fixtures. They do not estimate PSP performance or fraud reduction.
