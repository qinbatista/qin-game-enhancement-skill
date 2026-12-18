from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "scripts"))
import canvas


class Receiver(unittest.TestCase):
    def test_receiver_extension_is_opt_in_and_local(self):
        binding = ("Garden", "GardenCanvas", "Glow", "Garden/Stage/")
        path = "Resources/GlowFx/SurfaceLight.shader"
        self.assertNotIn("ArtLight.cginc", dict(canvas.templates(*binding))[path])
        with tempfile.TemporaryDirectory() as tmp:
            assets = Path(tmp).resolve()
            (assets / "Game").mkdir()
            for bad in ("../ArtLight.cginc", "ArtLight.cginc", "path/art.cginc", "Unsafe.cs"):
                with self.assertRaises(ValueError):
                    canvas.install(assets, *binding, response=bad)
                self.assertFalse((assets/path).exists())
            (assets / "Game/ArtLight.cginc").write_text("// Test receiver")
            canvas.install(assets, *binding, response="ArtLight.cginc")
            self.assertEqual((assets/path).read_text().count('#include "../../Game/ArtLight.cginc"'), 1)

    def test_fill_requires_a_distinct_source_and_bounded_parameters(self):
        fixture = dict(reference="test", rationale="Moon and a warm lamp", keyX=21, keyY=32, keyColor="ABCDEF",
                       sway=.1, period=2, intensity=.8, caustics=0, titleLift=0, surfaces=["shield"], strokes=[],
                       fillColor="FFCC66", fillX=1200, fillY=300, fillRadius=256, fillIntensity=.95)
        def check(**kw):
            canvas.validate_direction(dict(fixture, **kw), "test", "Light", set(), "shield")
        check()
        for invalid in (dict(fillColor="bad"),dict(fillX=20,fillY=32),dict(fillRadius=0),
                        dict(fillIntensity=float("nan")),dict(fillX=-5)):
            with self.assertRaises(ValueError):
                check(**invalid)
