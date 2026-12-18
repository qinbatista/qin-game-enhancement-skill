using System;
using UnityEngine;
using static QinCanvasKit.QinStageLayer.Shape;

namespace QinCanvasKit
{
    // All coordinates and paths come from this artwork's motion plan. No global theme selector.
    [Serializable]
    public sealed class ArtDirection
    {
        public string reference, rationale, keyColor;
        public float keyX, keyY, sway, period, intensity, caustics, titleLift;
        public bool symbolGlints;
        public string fillColor;
        public float fillX, fillY, fillRadius, fillIntensity;
        public bool HasFill => !string.IsNullOrEmpty(fillColor) && fillIntensity > 0;
        public string[] surfaces;
        public Stroke[] strokes;

        [Serializable]
        public sealed class Stroke
        {
            public string cue, shape, color;
            public int count;
            public float x, y, dx, dy, spread, bend, size, seconds;
            [NonSerialized] public Color pigment;
        }

        public bool HasCue(string _cue)
        {
            if (strokes != null)
                foreach (Stroke stroke in strokes) if (stroke.cue == _cue) return true;
            return false;
        }

        public void Bind()
        {
            foreach (Stroke stroke in strokes) stroke.pigment = QinCanvasHost.Tint(stroke.color);
        }

        public bool Lit(string _name)
        {
            foreach (string id in surfaces)
                if (id == _name || (id == "symbols" && _name.StartsWith("symbol-", StringComparison.Ordinal))) return true;
            return false;
        }

        public void Paint(QinStageLayer _layer, string _cue, float _age, Vector2 _origin, Vector2 _end)
        {
            bool idle = _cue == "Idle";
            foreach (Stroke s in strokes)
            {
                if (s.cue != _cue) continue;
                for (int i = 0; i < s.count; i++)
                {
                    float seed = i * 2.39996f;
                    float progress = _age / s.seconds;
                    float t = idle ? Mathf.Repeat(progress + i / (float)s.count, 1) : progress - i * .26f / s.count;
                    if (t < 0 || t >= 1) continue;
                    float arch = Mathf.Sin(Mathf.PI*t);
                    float dx = s.spread * Mathf.Cos(seed) * (idle ? 1 : t) + s.bend * Mathf.Sin(seed + 6*t) * arch;
                    Vector2 at = _origin + new Vector2(s.x + s.dx*t + dx, s.y + s.dy*t);
                    if (_cue == "Collect")
                        at = Vector2.Lerp(_origin, _end, Mathf.SmoothStep(0, 1, t)) + new Vector2(dx, -s.bend*arch);
                    float size = s.size * (.78f + .19f*Mathf.Cos(seed));
                    switch (s.shape)
                    {
                        case "bubble":
                            at.y -= 27*t*t;
                            _layer.Emit(Ring, at, size, s.pigment, .62f*arch);
                            _layer.Emit(Halo, at + new Vector2(-.21f, -.26f)*size, size*.42f, Color.white, arch);
                            break;
                        case "note":
                            // A tilted head, stem and flag independent of any installed music font.
                            _layer.Emit(Halo, at, size, s.pigment, .42f*arch);
                            _layer.Emit(Snow, at, size*.48f, s.pigment, arch, .35f, 1.44f);
                            _layer.Emit(Snow, at + new Vector2(.18f,-.32f)*size, size*.99f, s.pigment, arch, -.12f, .136f);
                            _layer.Emit(Snow, at + new Vector2(.32f,-.56f)*size, size*.52f, s.pigment, arch, .8f, .34f);
                            break;
                        case "pulse":
                            _layer.Emit(Ring, at, size*(.4f+1.3f*t), s.pigment, arch*(1-t), 0, 1.27f);
                            break;
                        case "ribbon":
                            _layer.Emit(Vapour, at, size, s.pigment, .48f*arch, Mathf.Atan2(-s.dy, s.dx), 2.1f, seed+t);
                            break;
                        case "spark":
                            _layer.Emit(Star, at, size, s.pigment, arch, t*3+seed);
                            break;
                        case "petal":
                            _layer.Emit(Snow, at, size, s.pigment, .93f*arch, t*5+seed, .42f+.24f*Mathf.Cos(seed+7*t));
                            break;
                    }
                }
            }
        }
    }
}
