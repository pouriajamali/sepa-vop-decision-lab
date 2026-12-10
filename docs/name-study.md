# Synthetic name study

Treat each fixture row as an independent identity comparison. The `sameEntity` label represents a fictional registry fact and has a written basis. It is not inferred from the input strings. Some rows intentionally repeat the same input pair with different identity labels to show what a name-only rule cannot resolve.

| Method | True match | True non-match | False match | False non-match |
| --- | ---: | ---: | ---: | ---: |
| Ordinal exact | 1 | 4 | 1 | 6 |
| Folded with initials | 5 | 2 | 3 | 2 |

False match means the heuristic accepts a pair from two entities. False non-match means it rejects a pair from one entity. The folded method decomposes Unicode, drops combining marks, tokenizes at punctuation, uppercases invariantly and accepts initials in corresponding token positions if at least one whole token matches. It can accept a different given name that shares an initial or conflate accent variants. It still rejects all-initial pairs without a full shared token and does not expand the Æ ligature.

These authored labels test abbreviations, compound names and special characters. No inference about population error rates follows from this sample. No method is used to generate the fixture-backed PSP outcomes.

[Labelled cases](../fixtures/names/pairs.json) · [Independent expected counts and accepted IDs](../fixtures/names/pairs.expected.json) · [Official matching recommendations](https://www.europeanpaymentscouncil.eu/document-library/guidance-documents/epc-recommendations-matching-processes-under-vop-scheme)
