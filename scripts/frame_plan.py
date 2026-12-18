"""Turn reviewed visual landmarks into a source-bound implementation and replay plan."""
import argparse
import hashlib
import json
from pathlib import Path

# A single still cannot identify the renderer, event or physical hinge. The reviewer
# names visible evidence. These traits choose a concrete owner without guessing timing.
OWNERS = {"joint": "animation", "rigid": "animation", "flow": "shader", "emission": "shader",
          "reflection": "shader", "receiver": "lighting", "trail": "vfx", "airborne": "vfx",
          "impact": "vfx", "overlap": "effects", "readout": "steady", "input": "steady", "fixed": "steady"}


def rect(box, width, height):
    if not isinstance(box, list) or len(box) != 4 or any(type(n) is not int for n in box):
        raise ValueError(f"Expected integer xywh: {box}")
    x, y, w, h = box
    if min(x, y) < 0 or min(w, h) < 4 or x + w > width or y + h > height:
        raise ValueError(f"Out of bounds: {box}")
    return box


def compile_frame(image, observations, *, bindings=None, cues=None):
    """Input boxes use original pixels. Explicit probes use the target player's coordinates."""
    from PIL import Image
    sha = hashlib.sha256(image.read_bytes()).hexdigest()
    if observations.get("sourceSha") != sha:
        raise ValueError("The selection belongs to a different image")
    with Image.open(image) as src:
        width, height = src.size
        src.verify()
    viewport = observations.get("viewport", [1280, 720])
    if len(viewport) != 2 or any(type(n) is not int or n < 32 for n in viewport):
        raise ValueError("Invalid viewport")
    groups = dict(moving={}, lighting={}, steady={})
    entries, events, used = {}, {}, set()
    for row in observations["regions"]:
        key, trait = row["id"], row["trait"]
        if not key or key in entries or trait not in OWNERS:
            raise ValueError(f"Unknown or repeated landmark: {key} / {trait}")
        x, y, w, h = rect(row["box"], width, height)
        owner = OWNERS[trait]
        for field in ("evidence", "binding", "driver", "reset"):
            if not isinstance(row.get(field), str) or not row[field].strip():
                raise ValueError(f"Missing {field} for {key}")
        if bindings is not None and row["binding"] not in bindings:
            raise ValueError("Missing binding: " + row["binding"])
        if trait == "joint":
            anchor = row.get("pivot", [])
            if len(anchor) != 2 or not (x <= anchor[0] <= x+w and y <= anchor[1] <= y+h):
                raise ValueError(f"Check attachment for {key}")
        if owner == "lighting" and observations["lighting"] != "Light":
            raise ValueError(f"Unlit surface cannot receive dynamic light: {key}")
        trigger = row.get("trigger", "Idle")
        if trigger != "Idle":
            if owner == "steady" or (cues is not None and trigger not in cues):
                raise ValueError(f"Invalid trigger for {key}")
            events.setdefault(trigger, []).append(key)
        else:
            group = owner if owner in groups else "moving"
            box = row.get("probe", [round(val * axis / size) for val, axis, size in
                                     zip(row["box"], viewport * 2, [width, height] * 2)])
            box = rect(box, *viewport)
            if tuple(box) in used:
                raise ValueError("Reused probe: " + key)
            groups[group][key] = box
            used.add(tuple(box))
        entries[key] = dict(row, owner=owner)
    if not groups["steady"] or not (groups["moving"] or groups["lighting"]):
        raise ValueError("Include independent motion and stable controls")
    if observations.get("lighting") not in ("Light", "Unlight", "Unlit"):
        raise ValueError("Select the lighting policy")
    return dict(schema=1, sourceSha=sha, sourceSize=[width, height], viewport=viewport,
                entries=entries, events=events, motionReview=dict(sourceSha=sha, **groups))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("image", type=Path)
    parser.add_argument("observations", type=Path)
    args = parser.parse_args()
    print(json.dumps(compile_frame(args.image, json.loads(args.observations.read_text())),
                     ensure_ascii=False, indent=2))
