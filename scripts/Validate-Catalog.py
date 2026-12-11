#!/usr/bin/env python3
"""Cross-platform catalog & art manifest validator for LIFE — The Butterfly Effect."""
import hashlib
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CATALOG_DIR = os.path.join(ROOT, "Assets", "StreamingAssets", "LifeCatalog")
ART_MANIFEST = os.path.join(ROOT, "Assets", "_Life", "Art", "asset-manifest.json")

VALID_STATS = {
    "health", "mood", "energy",
    "knowledge", "careerSkill", "creativity",
    "social", "reputation", "belonging",
    "curiosity", "persistence", "openness", "caution"
}
VALID_EFFECTS = {
    "statDelta", "moneyDelta", "relationshipDelta",
    "addMemory", "addFlag", "scheduleEffect",
    "unlockOpportunity", "educationTransition",
    "careerTransition", "journalEntry", "grantAchievement"
}
PLACEHOLDER_RE = re.compile(r"\{\{([a-zA-Z0-9_]+)\.([a-zA-Z0-9_]+)\}\}")

errors = []


def load_json(path):
    with open(path, "r", encoding="utf-8") as f:
        return json.load(f)


def check_effect(scope, eff, slots, depth=0):
    if depth > 3:
        errors.append(f"{scope}: scheduleEffect depth > 3")
        return
    t = eff.get("type")
    if t not in VALID_EFFECTS:
        errors.append(f"{scope}: unsupported effect type '{t}'")
        return
    if t == "statDelta" and eff.get("stat") not in VALID_STATS:
        errors.append(f"{scope}: invalid stat '{eff.get('stat')}'")
    if t == "relationshipDelta":
        if eff.get("target") not in slots:
            errors.append(f"{scope}: undeclared target slot '{eff.get('target')}'")
    if t == "scheduleEffect":
        if eff.get("delayTicks", 0) <= 0:
            errors.append(f"{scope}: delayTicks must be > 0")
        nested = eff.get("effect")
        if not nested:
            errors.append(f"{scope}: missing nested effect")
        else:
            check_effect(f"{scope}.effect", nested, slots, depth + 1)


def main():
    manifest = load_json(os.path.join(CATALOG_DIR, "catalog-manifest.json"))
    if manifest.get("schemaVersion") != 1:
        errors.append("catalog-manifest.json: schemaVersion must be 1")

    locations = load_json(os.path.join(CATALOG_DIR, "locations.json"))
    loc_ids = set()
    for loc in locations:
        lid = loc.get("id")
        if not lid or lid in loc_ids:
            errors.append(f"locations.json: missing or duplicate id '{lid}'")
        loc_ids.add(lid)

    npcs = load_json(os.path.join(CATALOG_DIR, "npcs.json"))
    npc_ids = set()
    for npc in npcs:
        nid = npc.get("id")
        if not nid or nid in npc_ids:
            errors.append(f"npcs.json: missing or duplicate id '{nid}'")
        npc_ids.add(nid)

    activities = load_json(os.path.join(CATALOG_DIR, "activities.json"))
    act_ids = set()
    for act in activities:
        aid = act.get("id")
        if not aid or aid in act_ids:
            errors.append(f"activities.json: missing or duplicate id '{aid}'")
        act_ids.add(aid)
        if act.get("locationId") not in loc_ids:
            errors.append(f"activity:{aid}: unknown locationId '{act.get('locationId')}'")
        slots = {"target"} if act.get("targetNpcId") else set()
        for idx, eff in enumerate(act.get("effects", [])):
            check_effect(f"activity:{aid}.effects[{idx}]", eff, slots)

    events = load_json(os.path.join(CATALOG_DIR, "events.json"))
    ev_ids = set()
    for ev in events:
        eid = ev.get("id")
        if not eid or eid in ev_ids:
            errors.append(f"events.json: missing or duplicate id '{eid}'")
        ev_ids.add(eid)
        if ev.get("minAge", -1) < 0 or ev.get("maxAge", -1) < ev.get("minAge", 0):
            errors.append(f"event:{eid}: invalid age range")
        slots = {a["slot"] for a in ev.get("actors", []) if "slot" in a}
        for field in ("title", "description"):
            for m in PLACEHOLDER_RE.finditer(ev.get(field, "")):
                if m.group(1) != "player" and m.group(1) not in slots:
                    errors.append(f"event:{eid}.{field}: undeclared placeholder slot '{m.group(1)}'")
        choices = ev.get("choices", [])
        if not choices:
            errors.append(f"event:{eid}: must have choices")
        if not any("requires" not in c for c in choices):
            errors.append(f"event:{eid}: must have at least one unconditional choice")
        for c in choices:
            for idx, eff in enumerate(c.get("effects", [])):
                check_effect(f"event:{eid}.choice:{c.get('id')}.effects[{idx}]", eff, slots)

    # Validate Art Manifest if present
    asset_count = 0
    if os.path.exists(ART_MANIFEST):
        am = load_json(ART_MANIFEST)
        for item in am.get("assets", []):
            asset_count += 1
            rel_path = item.get("path", "")
            abs_path = os.path.join(ROOT, rel_path.replace("/", os.sep))
            if not os.path.exists(abs_path):
                errors.append(f"asset-manifest: missing file {rel_path}")
                continue
            h = hashlib.sha256(open(abs_path, "rb").read()).hexdigest()
            if h != item.get("sha256"):
                errors.append(f"asset-manifest: sha256 mismatch for {rel_path}")

    if errors:
        print(f"VALIDATION FAILED ({len(errors)} errors):")
        for e in errors:
            print("  -", e)
        return 1

    print(f"VALIDATION PASSED: {len(locations)} locations, {len(npcs)} NPCs, {len(activities)} activities, {len(events)} events, {asset_count} art assets.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
