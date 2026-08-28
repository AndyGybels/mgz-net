#!/usr/bin/env python3
"""Generate expected_headers.json from upstream mgz-fast (the oracle)."""
import json, sys, pathlib
UP = "/private/tmp/claude-501/-Users-andygybels-Projects-mgz-net/4cc7457e-ee75-4b65-8509-de50a575a4ec/scratchpad/mgz-fast"
sys.path.insert(0, UP)
from mgz.fast.header import parse

out = {}
recs = sorted(pathlib.Path("tests/MgzNet.Tests/recs").iterdir())
for rec in recs:
    if rec.suffix not in (".mgz", ".mgx", ".mgl", ".aoe2record"):
        continue
    try:
        with open(rec, "rb") as h:
            d = parse(h)
        out[rec.name] = {
            "ok": True,
            "version": d["version"].name,
            "game_version": d["game_version"],
            "save_version": round(d["save_version"], 2),
            "num_players": len(d["players"]),
            "players": [
                {"number": p["number"], "name": p["name"].decode("utf-8", "replace"),
                 "civilization_id": p["civilization_id"], "color_id": p["color_id"],
                 "diplomacy": p["diplomacy"]}
                for p in d["players"]
            ],
            "map_id": d["scenario"]["map_id"],
            "difficulty_id": d["scenario"]["difficulty_id"],
            "map_dimension": d["map"]["dimension"],
            "restore_time": d["map"]["restore_time"],
            "lobby_seed": d["lobby"]["seed"],
            "lobby_population": d["lobby"]["population"],
            "lobby_game_type_id": d["lobby"]["game_type_id"],
            "speed": round(d["metadata"]["speed"], 2),
            "owner_id": d["metadata"]["owner_id"],
            "de_guid": d["de"]["guid"] if d["de"] else None,
            "de_rated": d["de"]["rated"] if d["de"] else None,
            "de_lobby": d["de"]["lobby"] if d["de"] else None,
            "de_num_players": len(d["de"]["players"]) if d["de"] else None,
        }
    except Exception as e:  # noqa
        out[rec.name] = {"ok": False, "error": f"{type(e).__name__}: {e}"}
json.dump(out, open("tests/MgzNet.Tests/fixtures/expected_headers.json", "w"), indent=1)
print(json.dumps({k: v["ok"] for k, v in out.items()}, indent=1))
