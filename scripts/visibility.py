"""Measure actual pixels in the Player. There is no dependency on a theme's shader names."""
from PIL import Image, ImageChops



# Sample slow ambient effects past their turning point. Keep the same regions,
# per-channel thresholds, fixed poses and full-stop checks for every sample.
SAMPLING = dict(intervalMs=650, live=6, reduced=3, resumed=6)


def frame_groups(reduced):
    groups = {"fixed":["idle-early","lite"]}
    for state in (("live", "reduced", "resumed") if reduced else ("live",)):
        groups[state] = [f"idle-{state}-{i}" for i in range(SAMPLING[state])]
    return groups


def regions(spec, source, lit):
    if spec is None:
        return {"player": [0, 0, 1280, 720]}, {}
    if not isinstance(spec, dict) or not source or spec.get("sourceSha") != source:
        raise ValueError("动效测区与本图不匹配")
    groups = [spec.get("moving"), spec.get("lighting", {}), spec.get("steady")]
    if not all(isinstance(g, dict) for g in groups) or not groups[0] or not groups[2]:
        raise ValueError("需同时指定运动区和静止区")
    seen = set()
    for group in groups:
        for name, box in group.items():
            if not name or name in seen or not isinstance(box, list) or len(box) != 4 or any(type(n) != int for n in box):
                raise ValueError("动效测区重复或坐标无效")
            seen.add(name)
            x, y, w, h = box
            if min(x,y)<0 or min(w,h)<4 or x+w>1280 or y+h>720:
                raise ValueError("动效测区超出 1280×720 画面")
    return {**groups[0], **(groups[1] if lit else {})}, groups[2]


def differences(paths, areas):
    """Range over all samples, threshold at 10/255 in any one RGB channel."""
    frames = []
    for path in paths:
        with Image.open(path) as frame:
            if frame.size != (1280, 720):
                raise ValueError("需要 1280×720 的 WebGL 实机截图")
            frames.append(frame.convert("RGB"))
    if len(frames)<2:
        raise ValueError("需要至少两帧")
    low = high = frames[0]
    for frame in frames[1:]:
        low = ImageChops.darker(low, frame)
        high = ImageChops.lighter(high, frame)
    red,green,blue = ImageChops.subtract(high,low).split()
    diff = ImageChops.lighter(ImageChops.lighter(red,green),blue)
    result = {}
    for key,(x,y,w,h) in areas.items():
        hist = diff.crop((x,y,x+w,y+h)).histogram()
        changed = sum(hist[10:])
        result[key] = dict(pixels=w*h, changed=changed, percent=round(100*changed/(w*h),3),
                           mean=round(sum(i*n for i,n in enumerate(hist))/(w*h),2))
    return result


def check(report, moving, steady):
    for phase in ("fixed","live","resumed"):
        if phase not in report:
            continue
        for key, values in report[phase].items():
            if key in moving and values["changed"] < max(6,values["pixels"]*.0005):
                raise ValueError(f"特效在画面中不可见，请检查 {phase} / {key} 的材质、遮挡与锚点")
            if key in steady and values["changed"] > 0:
                raise ValueError(f"特效覆盖了应保持静止的区域 {phase} / {key}")
    for key,v in report.get("reduced",{}).items():
        if v["changed"] > 0:
            raise ValueError("减少动态效果后仍在运动 "+key)


