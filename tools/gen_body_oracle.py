#!/usr/bin/env python3
"""Body oracle: op/action counts per rec for a sample of recordings."""
import io, json, sys, pathlib
UP = "/private/tmp/claude-501/-Users-andygybels-Projects-mgz-net/4cc7457e-ee75-4b65-8509-de50a575a4ec/scratchpad/mgz-fast"
sys.path.insert(0, UP)
from mgz import fast
from mgz.fast.header import decompress
from collections import Counter

SAMPLE = ["small.mgz", "de-13.34.aoe2record", "de-26.21.aoe2record", "de-50.4.aoe2record",
          "de-67.2.aoe2record", "hd-5.8.aoe2record", "AgeIIDE_Replay_502026777.aoe2record"]
out = {}
for name in SAMPLE:
    p = pathlib.Path("tests/MgzNet.Tests/recs") / name
    try:
        raw = p.read_bytes()
        data = io.BytesIO(raw)
        decompress(data)  # consumes exactly the header; stream now at body start
        fast.meta(data)
        ops, actions = Counter(), Counter()
        while True:
            try:
                op, payload = fast.operation(data)
            except EOFError:
                break
            ops[op.name] += 1
            if op.name == 'ACTION':
                actions[payload[0].name] += 1
        out[name] = {"ok": True, "ops": dict(ops), "actions": dict(actions)}
    except Exception as e:  # noqa
        out[name] = {"ok": False, "error": f"{type(e).__name__}: {e}"}
json.dump(out, open("tests/MgzNet.Tests/fixtures/expected_bodies.json", "w"), indent=1)
print(json.dumps(out, indent=1, default=str)[:3000])
