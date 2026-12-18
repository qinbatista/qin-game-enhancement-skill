"""Keep scene-specific VFX out of Unity Resources in the isolated WebGL player."""
import hashlib
import json
import re



LIMIT = 32768


def separate(path):
    motion = json.loads(path.read_text())
    if motion.get("direction"):
        motion["direction"]["strokes"] = []
        path.write_text(json.dumps(motion, ensure_ascii=False, indent=2) + "\n")


def publish(motion_file, site, manifest):
    motion = json.loads(motion_file.read_text())
    strokes = (motion.get("direction") or {}).get("strokes", [])
    if not isinstance(strokes, list) or len(strokes) > 64 or sum(s["count"] for s in strokes) > 160:
        raise ValueError("粒子数量超出引擎预算")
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
