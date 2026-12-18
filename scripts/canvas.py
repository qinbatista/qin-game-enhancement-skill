"""Reference-driven Canvas rendering for Unity. The caller supplies game events and host bindings."""
import hashlib
import json
import math
from pathlib import Path
import re

ASSETS = Path(__file__).resolve().parents[1] / "assets"


def templates(namespace, host, prefix, shader_root, *, response=None):
    """Preserve all Unity GUIDs while resolving the host's existing C# and ShaderLab names."""
    if not all(re.fullmatch(r"[a-zA-Z_]\w*", value) for value in (namespace, host, prefix)):
        raise ValueError("Invalid binding")
    if not re.fullmatch(r"[a-zA-Z0-9_/-]+/", shader_root):
        raise ValueError("Invalid shader root")
    def bind(s):
        return (s.replace("Qin/Canvas/", shader_root).replace("QinCanvasHost", host)
                .replace("QinCanvasKit", namespace).replace("QinStage", prefix))
    for name, sha in json.loads((ASSETS / "canvas.json").read_text()).items():
        source = ASSETS / "canvas" / name
        if source.resolve() != source or not source.is_relative_to(ASSETS / "canvas"):
            raise ValueError(f"Redirected Canvas file {source}")
        raw = source.read_bytes()
        if hashlib.sha256(raw).hexdigest() != sha:
            raise ValueError(f"Canvas manifest mismatch {source}")
        content = bind(raw.decode())
        if response and name.endswith("/SurfaceLight.shader"):
            if not re.fullmatch(r"[A-Za-z][A-Za-z0-9_]*\.cginc", response):
                raise ValueError("Invalid receiver include")
            marker = "// QIN_RECEIVER_RESPONSE"
            if content.count(marker) != 1:
                raise ValueError("Missing receiver hook")
            content = content.replace(marker, f'#include "../../Game/{response}"')
        yield bind(name), content


def install(assets, *binding, response=None):
    """Only populate a fresh receiver. A collision never overwrites a game edit."""
    pending = list(templates(*binding, response=response))
    if response:
        include = assets / "Game" / response
        if not include.is_file() or include.resolve() != include:
            raise ValueError("Missing or redirected receiver include")
    for name, content in pending:
        target = assets / name
        if target.resolve() != target or target.exists():
            raise ValueError(f"Occupied Canvas target {name}")
    for name, content in pending:
        target = assets / name
        target.parent.mkdir(parents=True, exist_ok=True)
        with target.open("x", encoding="utf-8") as stream:
            stream.write(content)


def within(value, low, high):
    return type(value) in (int, float) and low <= value <= high and math.isfinite(value)


def validate_motion(plan, source, *, roles, tracks, count, cues, surfaces):
    if type(count) is not int or count < 0:
        raise ValueError("Invalid track count")
    if not isinstance(plan, dict) or plan.get("lighting") not in ("Light", "Unlight", "Unlit"):
        raise ValueError("lighting 请选择 Light 或 Unlight")
    seconds = plan.get("snowSeconds", 0)
    if not within(seconds, 0, 600) or 0 < seconds < 1:
        raise ValueError("snowSeconds 为 0 或 1 到 600 秒")
    if not within(plan.get("normalStrength", 1), 0, 2):
        raise ValueError("normalStrength 需要在 0 到 2 之间")
    if plan.get("sourceSha", "") != (source or ""):
        raise ValueError("Motion 与原图摘要不同，请根据当前原画重新定位")
    if type(plan.get("reduced")) is not bool or type(plan.get("aurora")) is not bool:
        raise ValueError("reduced 和 aurora 必须是布尔值")
    counts = [plan.get(k) for k in ("farSnow", "middleSnow", "nearSnow")]
    if any(type(c) is not int or c < 0 for c in counts) or sum(counts) > 640:
        raise ValueError("三层粒子需为非负整数，总数不能大于 640")
    twist = plan.get("twist")
    if not within(plan.get("floatPixels"), 0, 6) or not isinstance(twist, list) or len(twist) != count or any(
            not within(angle, -12, 12) for angle in twist):
        raise ValueError("检查悬浮范围 0–6 和每个部件的摆角 −12° 到 12°")
    if "symbolTracks" in plan and (not isinstance(plan["symbolTracks"],list) or len(plan["symbolTracks"])!=count or
            any(k not in tracks for k in plan["symbolTracks"])):
        raise ValueError("需要 为每个部件绑定一条已注册的动画")
    anchors = plan.get("anchors")
    if not isinstance(anchors, list) or len(anchors) > 128:
        raise ValueError("anchors 应当是最多 128 项的数组")
    if not source and (anchors or sum(counts) or plan["aurora"]):
        raise ValueError("环境动效需绑定具体原画")
    for i, point in enumerate(anchors):
        if (not isinstance(point, dict) or not isinstance(point.get("role"), str) or point["role"] not in roles
                or not within(point.get("x"), 0, 1600) or not within(point.get("y"), 0, 900)
                or not within(point.get("size"), 1, 400) or not within(point.get("period"), .25, 120)):
            raise ValueError(f"检查动效锚点 anchors[{i}] 的角色、1600×900 坐标、大小和周期")
    if "direction" in plan:
        validate_direction(plan["direction"], source, plan["lighting"], cues, surfaces)
    return plan


def verify_passes(folder, roles, shader_root):
    roles.update(p.stem for p in (folder).glob("*.mat"))
    for role in sorted(roles):
        shader = folder / (role + ".shader")
        mat = folder / (role + ".mat")
        if not (shader.is_file() and mat.is_file() and Path(str(shader)+".meta").is_file()):
            raise ValueError(f"{role} 缺少对应的 Shader、材质或标识文件")
        ref = re.search(r"(?m)^guid: ([a-f0-9]{32})$", Path(str(shader)+".meta").read_text())
        code = shader.read_text()
        if (not ref or not re.search(r'm_Shader:\s*\{fileID: 4800000, guid: '+ref[1]+r', type: 3\}', mat.read_text())
                or f'Shader "{shader_root}{role}"' not in code
                or not re.search(r"(?mi)^\s*Fallback\s+Off\s*$", code)
                or re.search(r"(?mi)^\s*(UsePass|Fallback\s+(?!Off\b))", code)):
            raise ValueError(f"{role} 的项目材质、Shader 或回退路径无效")


def require_audit(lines, stages):
    audited = {line.split("stage=")[1].split()[0] for line in lines if re.fullmatch(
        r'\[Materials\] stage=[\w-]+ graphics=[1-9]\d* bound=[1-9]\d* default=0', line)}
    absent = set(stages) - audited
    if absent:
        raise ValueError("没有收到自制材质检查结果 " + ", ".join(sorted(absent)))


SHAPES = ("bubble", "note", "pulse", "ribbon", "spark", "petal")


def validate_direction(art, source, lighting, cues, surface_pattern):
    if not isinstance(art, dict) or not source or art.get("reference") != source:
        raise ValueError("动效需要单独绑定当前原图，不能移用其他主题的灯位和轨迹")
    if not isinstance(art.get("rationale"), str) or len(art["rationale"].strip()) < 8:
        raise ValueError("请说明原图中的光源、受光材质和事件运动依据")
    def color(value):
        return isinstance(value, str) and re.fullmatch("[0-9a-fA-F]{6}", value)
    def ranges(obj, limits):
        for field, (low, high) in limits.items():
            if not within(obj.get(field), low, high):
                raise ValueError(f"美术动效参数 {field} 超界或缺失")
    ranges(art, dict(keyX=(0,1600), keyY=(0,900), sway=(0,1), period=(.5,120),
                     intensity=(0,1), caustics=(0,1), titleLift=(0,6)))
    parts = art.get("surfaces")
    if "fillColor" in art:
        if lighting != "Light" or not color(art["fillColor"]):
            raise ValueError("Select Light and a six-digit fill colour")
        ranges(art, dict(fillX=(0,1600), fillY=(0,900), fillRadius=(80,2400), fillIntensity=(.01,3)))
        if math.hypot(art["fillX"]-art["keyX"], art["fillY"]-art["keyY"]) < 80:
            raise ValueError("Separate the two light sources")
    if not color(art.get("keyColor")) or not isinstance(parts,list) or any(
            not isinstance(k,str) or not re.fullmatch(surface_pattern,k)
            for k in parts):
        raise ValueError("检查主光颜色与受光素材名")
    if lighting == "Light" and (not parts or art["intensity"] <= 0):
        raise ValueError("受光必须指定实际材质和强度")
    if type(art.get("symbolGlints", False)) is not bool:
        raise ValueError("symbolGlints 必须是布尔值")
    if lighting != "Light" and (parts or art["caustics"] or art["intensity"] or art.get("symbolGlints")):
        raise ValueError("保留原画明暗时，请清空受光材质和动态光量")
    strokes = art.get("strokes")
    if not isinstance(strokes, list) or len(strokes) > 32:
        raise ValueError("需要按本图设计的事件轨迹，最多 32 条")
    for s in strokes:
        if (not isinstance(s,dict) or s.get("cue") not in cues or s.get("shape") not in SHAPES
                or not color(s.get("color")) or type(s.get("count")) is not int):
            raise ValueError("检查触发事件、形态、数量和色值")
        ranges(s,dict(x=(-800,800),y=(-450,450),dx=(-1600,1600),dy=(-900,900),spread=(0,800),
                      bend=(-450,450),size=(1,450),seconds=(.15,60 if s["cue"]=="Idle" else 1.16),count=(1,36)))
    if sum(s["count"] for s in strokes) > 160:
        raise ValueError("单组动效粒子总数超过 160")
    return art


def signature(art):
    # Recolouring or nudging a light cannot turn the same set of event paths into new choreography.
    return sorted((s["cue"],s["shape"],round(s["dx"]/80),round(s["dy"]/80),round(s["bend"]/60))
                  for s in art["strokes"] if s["cue"] != "Idle")



def check_rig(game, plan):
    if not plan.is_file():
        return None
    import hashlib
    contract = json.loads(plan.read_text())
    formats = {".png",".apng",".jpg",".jpeg",".gif",".webp",".bmp",".tga",".tiff",".psd",".exr",
               ".ktx",".ktx2",".atlas",".spriteatlas",".spriteatlasv2",".mp4",".mov",".avi",".webm",".ogv"}
    media = {p.relative_to(game).as_posix():hashlib.sha256(p.read_bytes()).hexdigest()
             for p in (game/"Assets").rglob("*") if p.is_file() and p.suffix.lower() in formats}
    if not media or media != contract["media"]:
        raise ValueError("本次骨骼改版要求沿用原有贴图，请检查新增的图像、图集、视频或被替换的原件")
    curves = {}
    for clip in sorted((game/"Assets").rglob("*.anim")):
        data = clip.read_text()
        if not re.search(r"(?m)^  m_PPtrCurves: *\[\] *$", data):
            raise ValueError("骨骼改版不得用对象引用曲线切换贴图 "+clip.name)
        key = clip.relative_to(game).as_posix()
        if key in contract["clips"]:
            block = data.partition("  m_FloatCurves:")[2].partition("  m_PPtrCurves:")[0]
            curves[key] = len(re.findall(r"(?m)^    attribute: ",block))
    if not curves or curves != contract["clips"]:
        raise ValueError("缺少登记的骨骼动画或曲线，请核对 Unity 的可编辑片段")
    return dict(media=len(media), clips=curves, channels=sum(curves.values()))


def analyse(original, sha, lighting, procedural, zones, reward_cue, border_id, group_id):
    """Read-only study for a provisional board. Never infer a lamp, snowfall or themed objects from hue."""
    import numpy as np
    from PIL import Image
    with Image.open(original) as ref:
        h, w = ref.height, ref.width
        # Read the illustration at native coordinates on a sparse grid. No output images or crops.
        rgb = np.asarray(ref.convert("RGB"))[::max(1, h//144), ::max(1, w//256)].astype(float)/255
    h, w = rgb.shape[:2]
    luma = rgb @ [.2126, .7152, .0722]
    y, x = np.mgrid[0:h, 0:w]
    x, y = (x+.5)/w, (y+.5)/h
    top = (y < .38) & ((x < .31) | (x > .69))
    if not top.any():
        top = np.ones_like(x, dtype=bool)
    # Find the strongest coherent highlight rather than a single white glyph.
    light = top * np.maximum(0, luma - np.quantile(luma[top], .88))**2
    left, right = light[x<.5].sum(), light[x>=.5].sum()
    if left + right > 0:
        light *= (x < .5) if left > right else (x >= .5)
    else:
        light = top
    def center(a, weight):
        return float((a*weight).sum()/weight.sum())
    def tint(weight):
        color = np.average(rgb.reshape(-1,3), axis=0, weights=weight.ravel())
        return "".join(f"{int(c):02X}" for c in (255*color/max(.3, max(color))).clip(0,255))
    kx, ky = center(x,light), center(y,light)
    contrast = float(luma[top].std())
    # Only suggest relief when highlights are bright, directional and locally contrasted.
    asymmetry = abs(left-right)/max(.001, left+right)
    if lighting is None:
        lighting = "Light" if asymmetry > .32 and contrast > .14 and np.quantile(luma[top],.96) > .78 else "Unlight"
    lit = lighting == "Light"
    surfaces = []
    if lit:
        # Prefer a high-contrast border. Never light a frame drawn procedurally or assume an extra lamp.
        border = (abs(abs(x-.5)-.32) < .05) & (y > .18) & (y < .8)
        field = (abs(x-.5)<.25) & (y>.22) & (y<.75)
        rim = border_id not in procedural and border.any() and field.any() and luma[border].std() > luma[field].std()
        surfaces.append(border_id if rim else group_id)
    art = dict(reference=sha, keyX=round(1600*kx), keyY=round(900*ky), keyColor=tint(light),
               period=round(6+18*contrast,2), sway=0, intensity=round(min(.55, .08+contrast),3) if lit else 0,
               caustics=0, titleLift=0, surfaces=surfaces, strokes=[],
               rationale=f"原图上部两侧高亮重心 ({kx:.2f}, {ky:.2f})，局部明暗差 {contrast:.3f}。"
                         + ("建议 " + surfaces[0] + " 轻微受光。" if lit else "沿用画师明暗。")
                         + "按触发区域的边缘走向拟定短轨迹，需结合图中材质复核。")
    # Use edge orientation and highlight shape of each part of the illustration. Leave idle art still.
    for cue, u, v, radius in zones:
        zone = ((x-u)**2 + (y-v)**2 < radius**2)
        if not zone.any():
            zone = top
        weight = zone*(.002+np.maximum(0, luma-np.quantile(luma[zone], .69))**2)
        dx, dy = (x-center(x,weight))*1600, (y-center(y,weight))*900
        xx, xy, yy = (center(a, weight) for a in (dx*dx, dx*dy, dy*dy))
        angle = .5*math.atan2(2*xy, xx-yy)
        ratio = math.hypot(xx-yy,2*xy)/max(1,xx+yy)
        density = float((luma[zone] > .73).mean())
        strength = float(luma[zone].std())
        shape = "ribbon" if ratio > .56 else ("pulse" if density > .17 else "spark" if strength > .2 else "petal")
        scale = 1 if cue == reward_cue else .43
        distance = min(244, math.sqrt(xx+yy))*scale
        art["strokes"].append(dict(
            cue=cue, shape=shape, color=tint(weight), count=max(1, round(scale*(3+strength*22))),
            x=0, y=0, dx=round(math.cos(angle)*distance*(1 if kx>.5 else -1)),
            dy=round(-abs(math.sin(angle))*distance), spread=round(scale*math.sqrt(xx)),
            bend=round(math.sin(2*angle)*distance*.38), size=round((13+strength*47)*(.6+scale)),
            seconds=round(min(1.12,.18+.7*scale+strength*.53),2)))
    return art
