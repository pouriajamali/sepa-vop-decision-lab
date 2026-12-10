namespace VopLab;

public enum Outcome { Pending, Match, CloseMatch, NoMatch, Unavailable }

public enum Decision
{
    Requested, Waiting, Applied, TimedOut, AfterDeadline, NoActiveRequest,
    DifferentIntent, SupersededRevision, DifferentCorrelation,
    DuplicateResponse, AlreadyResolved
}

public sealed record RequestKey(string IntentId, int PayeeRevision, string CorrelationId);
public sealed record Response(RequestKey Key, Outcome Outcome, string? RegisteredName = null,
    string? Failure = null);
public sealed record Trace(DateTimeOffset AtUtc, Decision Decision, string Policy,
    RequestKey? Active, Outcome Visible, string? RegisteredName, string? Failure,
    string? Notice, Response? Received, Outcome? LastArrivalWins = null);

public sealed class PayerSession(TimeProvider clock)
{
    public const string Policy = "sample-v1.1";
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(5);
    private RequestKey? active;
    private DateTimeOffset deadline;
    private Outcome visible = Outcome.Pending;
    private Response? accepted;
    private bool timedOut;

    public Trace Start(RequestKey key)
    {
        var now = clock.GetUtcNow();
        active = key;
        deadline = now + Window;
        visible = Outcome.Pending;
        accepted = null;
        timedOut = false;
        return Snapshot(now, Decision.Requested);
    }

    public Trace Tick()
    {
        var now = clock.GetUtcNow();
        return Expire(now) ?? Snapshot(now, Decision.Waiting);
    }

    public Trace[] Receive(Response response)
    {
        var now = clock.GetUtcNow();
        var expiry = Expire(now);
        var decision = active switch
        {
            null => Decision.NoActiveRequest,
            _ when response.Key.IntentId != active.IntentId => Decision.DifferentIntent,
            _ when response.Key.PayeeRevision != active.PayeeRevision => Decision.SupersededRevision,
            _ when response.Key.CorrelationId != active.CorrelationId => Decision.DifferentCorrelation,
            _ when timedOut => Decision.AfterDeadline,
            _ when response == accepted => Decision.DuplicateResponse,
            _ when accepted is not null => Decision.AlreadyResolved,
            _ => Decision.Applied
        };

        if (decision == Decision.Applied)
        {
            accepted = response;
            visible = response.Outcome;
        }
        var receipt = Snapshot(now, decision, response);
        return expiry is null ? [receipt] : [expiry, receipt];
    }

    private Trace? Expire(DateTimeOffset now)
    {
        if (active is null || visible != Outcome.Pending || now < deadline)
            return null;

        visible = Outcome.Unavailable;
        timedOut = true;
        return Snapshot(now, Decision.TimedOut);
    }

    private Trace Snapshot(DateTimeOffset now, Decision decision, Response? received = null)
    {
        var notice = visible switch
        {
            Outcome.NoMatch => "The entered name does not match. Continuing could send funds to a different payee.",
            Outcome.Unavailable => "Verification could not be completed. Continuing could send funds to a different payee.",
            _ => null
        };
        return new Trace(now, decision, Policy, active, visible, accepted?.RegisteredName,
            timedOut ? "Timeout" : accepted?.Failure, notice, received);
    }
}
