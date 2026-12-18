from pathlib import Path
import hashlib
import sys
import tempfile
import unittest

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "scripts"))
import canvas
import frame_plan


class Motion(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name).resolve()

    def test_one_frame(self):
        file = self.root / "test.png"
        Image.new("RGB", (640, 360)).save(file)
        rows = [dict(id=str(i), box=[20*i, 10, 14, 14], trait=t, binding="prop", evidence=t,
                     pivot=[2, 14], driver="wind", reset="rest")
                for i, t in enumerate(["joint", "flow", "receiver", "trail", "readout", "impact"])]
        rows[-1]["trigger"] = "contact"
        plan = dict(sourceSha=hashlib.sha256(file.read_bytes()).hexdigest(), lighting="Light", regions=rows)
        out = frame_plan.compile_frame(file, plan, bindings={"prop"}, cues={"contact"})
        self.assertEqual(out["events"], {"contact": ["5"]})
        self.assertEqual(out["motionReview"]["steady"], {"4": [160, 20, 28, 28]})
        self.assertEqual([v["owner"] for v in out["entries"].values()],
                         ["animation", "shader", "lighting", "vfx", "steady", "vfx"])
        for bad in (dict(plan, lighting="Unlit"), dict(plan, sourceSha="other"), dict(plan, regions=rows[:3])):
            with self.assertRaises(ValueError):
                frame_plan.compile_frame(file, bad)
        for kw in (dict(bindings=set()), dict(cues=set())):
            with self.assertRaises(ValueError):
                frame_plan.compile_frame(file, plan, **kw)
        rows[0]["pivot"] = [81, 2]
        with self.assertRaises(ValueError):
            frame_plan.compile_frame(file, plan)

    def test_complete_kit(self):
        bind = ("Stage", "CanvasHost", "Demo", "Studio/Canvas/")
        canvas.install(self.root, *bind)
        fx = self.root / "Resources/DemoFx"
        canvas.verify_passes(fx, {"Canvas", "Particles", "SurfaceLight", "NormalBake"}, bind[-1])
        self.assertTrue((self.root / "Resources/DemoClips/Stage.controller").is_file())
        self.assertTrue((self.root / "Game/DemoPose.cs").is_file())
        with self.assertRaises(ValueError):
            canvas.install(self.root, *bind)
        with self.assertRaises(ValueError):
            list(canvas.templates("Unsafe/Path", *bind[1:]))
