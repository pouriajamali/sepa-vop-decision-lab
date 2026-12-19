# Copyright (c) 2026 Pouria Jamali. SPDX-License-Identifier: MIT
from datetime import datetime
import json
from pathlib import Path
import subprocess
import sys

fixtures = Path(__file__).resolve().parent
scenario = fixtures.parent / "closed-account.json"
command = ["dotnet", sys.argv[1]]
def run(*args):
    return json.loads(subprocess.check_output([*command, *args]))

result = run("shadow-rollout", str(scenario))
active = run("run", str(scenario))
shadow = run("run", str(scenario), "--policy", "preview-v2.0")
assert result["active"]["decision"] == active["timeline"][-1] == result["visible"]
assert result["shadow"]["decision"] == shadow["timeline"][-1]
assert result["active"]["input"] == result["shadow"]["input"]
def canonical_input(data):
    return (data["id"], datetime.fromisoformat(data["startUtc"]),
            [(step["atMs"], step["kind"], step.get("key"), step.get("payee"), step.get("override"))
             for step in data["events"]])
assert canonical_input(result["active"]["input"]) == canonical_input(json.loads(scenario.read_bytes()))
assert result["active"]["inputSha256"] == result["shadow"]["inputSha256"]
assert result["diff"]["activeOutcome"] == result["diff"]["shadowOutcome"] == "unavailable"
observed = {
    "activePolicy": result["active"]["policy"],
    "shadowPolicy": result["shadow"]["policy"],
    "customerOutcome": result["visible"]["visible"],
    "activeDetail": result["active"]["decision"]["detail"],
    "shadowDetail": result["shadow"]["decision"]["detail"],
    "publicReason": result["visible"]["failure"],
}
for key in ("unreviewedDisposition", "earlyDisposition", "reviewedDisposition", "regressionDisposition",
            "rollbackNewPolicy", "priorReplayEqual"):
    observed[key] = result[key]
assert observed == json.loads((fixtures / "expected.json").read_bytes())
assert result["beforeRollback"]["policy"] == "preview-v2.0"
assert result["beforeRollback"]["assignedOn"] == "2027-11-28"
assert result["afterRollback"]["assignedOn"] == "2027-11-29"
assert result["simulatedReview"]["digest"] == result["diff"]["digest"]
assert result["afterRollback"]["policy"] == "sample-v1.1"
assert result["beforeRollback"]["input"]["id"] != result["afterRollback"]["input"]["id"]
assert result == run("shadow-rollout", str(scenario))

print(json.dumps(result, indent=2))
print("PASS: active baseline, bound shadow difference, promotion holds and rollback replay.", file=sys.stderr)
