# Copyright (c) 2026 Pouria Jamali. SPDX-License-Identifier: MIT
from datetime import datetime, timedelta
import json
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory

fixtures = Path(__file__).resolve().parent
fixture = fixtures / "rollback-payee.json"
command = ["dotnet", sys.argv[1], "rollback-replay"]
baseline, preview = "sample-v1.1", "preview-v2.0"


def run(*args):
    return json.loads(subprocess.check_output([*command, str(fixture), *args]))


report = run()
primary = report["primary"]
shadow = report["shadow"]
start = datetime.fromisoformat("2027-11-28T09:00:00+00:00")
expected = [
    (0, 1, baseline, "requested", "pending"),
    (25, 1, baseline, "applied", "match"),
    (100, 2, preview, "requested", "pending"),
    (120, 2, preview, "applied", "closeMatch"),
    (121, 2, preview, "duplicateResponse", "closeMatch"),
    (200, 2, preview, "waiting", "closeMatch"),
    (200, 3, baseline, "requested", "pending"),
    (200, 3, baseline, "supersededRevision", "pending"),
    (201, 3, baseline, "supersededRevision", "pending"),
    (202, 3, baseline, "differentCorrelation", "pending"),
    (203, 3, baseline, "misattributedResponse", "pending"),
    (5199, 3, baseline, "applied", "match"),
    (5200, 3, baseline, "supersededRevision", "match"),
    (5300, 4, baseline, "requested", "pending"),
    (5310, 4, baseline, "applied", "unavailable"),
    (5311, 4, baseline, "supersededRevision", "unavailable"),
    (5400, 5, baseline, "requested", "pending"),
    (10400, 5, baseline, "timedOut", "unavailable"),
    (10400, 5, baseline, "afterDeadline", "unavailable"),
    (10401, 5, baseline, "supersededRevision", "unavailable"),
]


def timeline_key(event):
    elapsed = datetime.fromisoformat(event["atUtc"]) - start
    return (elapsed // timedelta(milliseconds=1),
            event["active"]["payeeRevision"], event["policy"], event["decision"], event["visible"])


assert [timeline_key(event) for event in primary] == expected
assert [timeline_key(event) for event in shadow] == [
    (ms, revision, preview, decision, outcome) for ms, revision, _, decision, outcome in expected
]
assert primary[10]["received"]["key"] == primary[10]["active"]
assert primary[10]["replyOrigin"] == primary[0]["active"]
assert primary[10]["received"]["outcome"] == "match"
assert primary[7]["received"]["key"] == primary[0]["active"]
assert primary[7]["lastArrivalWins"] == "match"
assert primary[11]["received"]["key"] == primary[11]["active"]
assert primary[14]["failure"] == shadow[14]["failure"] == "VerificationNotPossible"
assert primary[14]["detail"] is primary[15]["detail"] is None
assert shadow[14]["detail"] == shadow[15]["detail"] == "closedAccount"
assert primary[14]["notice"] != shadow[14]["notice"]
assert primary[17]["failure"] == primary[18]["failure"] == "Timeout"
assert primary[18]["received"]["outcome"] == "match"
assert run("--primary-only") == {**report, "shadow": None}
assert report == run()

with TemporaryDirectory() as directory:
    data = json.loads(fixture.read_bytes())
    variant = Path(directory) / "variant.json"

    def replay(data):
        variant.write_text(json.dumps(data), encoding="utf-8")
        return json.loads(subprocess.check_output([*command, str(variant)]))["primary"]

    data["primarySchedule"][2]["atMs"] = 115
    assert timeline_key(replay(data)[3]) == expected[3]

    events = data["scenario"]["events"]
    events[-2]["key"] = events[-1]["key"]
    stale_at_deadline = replay(data)
    assert timeline_key(stale_at_deadline[-3]) == expected[-3]
    assert stale_at_deadline[-2]["decision"] == "supersededRevision"
    events[-2] = {"atMs": 10400, "kind": "tick"}
    from_clock = replay(data)
    decision_fields = ("active", "policy", "visible", "notice", "failure", "detail")
    assert [stale_at_deadline[-2][field] for field in decision_fields] == [
        from_clock[-2][field] for field in decision_fields
    ]

    data["primarySchedule"][2]["atMs"] = data["primarySchedule"][1]["atMs"]
    variant.write_text(json.dumps(data), encoding="utf-8")
    failed = subprocess.run([*command, str(variant)], capture_output=True, text=True)
    assert failed.returncode == 1 and not failed.stdout and "increase strictly" in failed.stderr

print("PASS: 20 primary and 20 shadow rows, original binding, deadline, primary-only parity, deterministic replay and invalid schedule.")
