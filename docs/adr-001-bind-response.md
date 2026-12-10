# ADR 001 · Bind a response to the active request

Accepted for the synthetic lab.

A payer can change a recipient while a verification is in flight. An earlier and a later check can both complete correctly at the responding PSP and still deliver results in the opposite order.

Bind each active check to the payment-intent ID, the payee revision and the correlation ID. The replay processes events sequentially. At each delivery the requesting side expires the active window if due, checks all three components and accepts at most one terminal response. Each start clears the displayed result. A current Close Match retains the synthetic registered name after any discarded response. A repeated identical response and different content for the same completed key have separate audit decisions.

The deliberate comparator applies the last arrival while a request exists. It exhibits the failure on the reference fixture. A cancellation-only design also leaves a race with responses already in flight, and a revision-only check cannot distinguish retries.

The application uses a half-open five-second sample window and a virtual UTC clock so the exact boundary is reproducible. The sequence is a single-writer model. A real multi-writer implementation would need an atomic compare-and-set around publication, durable correlation, trusted time and authenticated PSP transport.
