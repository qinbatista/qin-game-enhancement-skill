"""Keep scene-specific VFX out of Unity Resources in the isolated WebGL player."""
import hashlib
import json
import re



LIMIT = 32768


def separate(path, *, bank=False, web=True):
    motion = json.loads(path.read_text())
    if motion.get("direction"):
        if bank:
            # Save only in the isolated project root, outside the imported asset tree.
            source = path.parents[2] / "qin-cue-source.json"
            with source.open("x", encoding="utf-8") as stream:
                stream.write(path.read_text())
        motion["direction"]["strokes"] = [] if web else [
            item for item in motion["direction"]["strokes"] if item["cue"] == "Idle"]
        path.write_text(json.dumps(motion, ensure_ascii=False, indent=2) + "\n")


def publish(motion_file, site, manifest, *, bank=False):
    motion = json.loads(motion_file.read_text())
    strokes = (motion.get("direction") or {}).get("strokes", [])
    if not isinstance(strokes, list) or len(strokes) > 64 or sum(s["count"] for s in strokes) > 160:
        raise ValueError("粒子数量超出引擎预算")
    if bank:
        strokes = [item for item in strokes if item["cue"] == "Idle"]
    profile = dict(schema=1, source=motion.get("sourceSha") or "", maxQuads=1024, density=100, strokes=strokes)
    raw = json.dumps(profile, ensure_ascii=False, separators=(",", ":"), allow_nan=False).encode()
    if len(raw) > LIMIT:
        raise ValueError("特效配置超过 32 KiB")
    digest = hashlib.sha256(raw).hexdigest()
    name = "fx-" + digest[:18] + ".json"
    (site/name).write_bytes(raw)
    manifest["effects"] = dict(url=name, sha256=digest, bytes=len(raw))


def checked(site, manifest):
    if "effects" not in manifest:
        return None
    entry = manifest["effects"]
    digest = entry["sha256"]
    if not re.fullmatch(r"[0-9a-f]{64}", digest) or entry["url"] != "fx-" + digest[:18] + ".json":
        raise ValueError("特效配置文件名无效")
    path = site/entry["url"]
    if (path.is_symlink() or not path.is_file() or not 0 < path.stat().st_size == entry["bytes"] <= LIMIT
            or hashlib.sha256(path.read_bytes()).hexdigest() != digest):
        raise ValueError("特效配置文件校验失败")
    return path


def retire(site, old, current):
    if old.get("effects") != current.get("effects"):
        try:
            path = checked(site, old)
        except (KeyError, TypeError, ValueError):
            return  # Preserve local edits and any unrecognised files.
        if path and path.name != current.get("effects", {}).get("url"):
            path.unlink()


def verify_bank(motion, content, key):
    """Compare the published Unity TextAsset with all non-ambient source tracks in order."""
    import math
    tracks = [s for s in motion["direction"]["strokes"] if s["cue"] != "Idle"]
    if (content.get("schema") != 1 or content.get("key") != key or not motion.get("sourceSha")
            or motion["sourceSha"] != content.get("source") or not tracks
            or len(content.get("strokes", [])) != len(tracks)):
        raise ValueError("Wrong event bank target, identity or count")
    for source, actual in zip(tracks, content["strokes"], strict=True):
        if any(source.get(k) != actual.get(k) for k in ("cue", "shape", "color", "count")):
            raise ValueError("Changed event identity")
        for name in ("x", "y", "dx", "dy", "spread", "bend", "size", "seconds"):
            if not math.isclose(actual[name], source.get(name, 0), abs_tol=1e-6, rel_tol=1e-6):
                raise ValueError("Changed effect parameter " + name)
    return dict(key=key, source=motion["sourceSha"], tracks=[s["cue"] for s in tracks])


def audit_web_bank(motion, files):
    import UnityPy
    paths = [p for p in files if p.suffix == ".bundle"]
    if any(p.name.startswith("qin.fx.native") for p in paths):
        raise ValueError("Native-only bundle in WebGL player")
    targets = [p for p in paths if p.name.startswith("qin.fx.web_")]
    if len(targets) != 1:
        raise ValueError("Expected one WebGL gameplay bank")
    payloads = [obj.read().m_Script for obj in UnityPy.load(str(targets[0])).objects if obj.type.name == "TextAsset"]
    if len(payloads) != 1:
        raise ValueError("Unexpected WebGL cue bundle contents")
    return verify_bank(motion, json.loads(payloads[0]), "qin.fx.web")
