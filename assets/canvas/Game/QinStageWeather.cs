using UnityEngine;
using static QinCanvasKit.QinStageLayer.Shape;

namespace QinCanvasKit
{
    // Particles are evaluated in scene time so recording, fast reels and
    // different display rates follow the same path. Never consume game RNG.
    public sealed class QinStageWeather
    {
        private struct Flake
        {
            public float X, Y, Size, Speed, Phase, Wind, Flutter;
        }

        private const float TAU = 2 * Mathf.PI;
        private static readonly Color ice = new Color(.43f, .91f, 1);
        private static readonly Color white = new Color(.86f, .96f, 1);
        private static readonly Color warm = new Color(1, .49f, .095f);
        private readonly QinStageMotion motion;
        private readonly QinStageLayer air;
        private readonly QinStageLayer foreground;
        private readonly Flake[] flakes;
        private float time;
        private float _falling = 1;
        private readonly System.Func<QinStageMotion.Anchor, Vector2> follow;

        public QinStageWeather(Transform _root, QinStageMaterials _paint, System.Func<QinStageMotion.Anchor, Vector2> _follow)
        {
            motion = _paint.Motion;
            follow = _follow;
            flakes = new Flake[motion.farSnow + motion.middleSnow + motion.nearSnow];
            System.Random rng = new System.Random(5191);
            float Next() => (float)rng.NextDouble();
            for (int i = 0; i < flakes.Length; i++)
            {
                int depth = i < motion.farSnow ? 0 : i < motion.farSnow + motion.middleSnow ? 1 : 2;
                flakes[i] = new Flake
                {
                    X = Next() * 1720, Y = Next() * 980,
                    Size = depth == 0 ? 2.7f + 3.6f * Next() : depth == 1 ? 5 + 6 * Next() : 10 + 13 * Next(),
                    Speed = (depth == 0 ? 45 : depth == 1 ? 97 : 173) * (.74f + .58f * Next()),
                    Phase = Next() * TAU, Wind = (depth + 1) * (12 + 12 * Next()), Flutter = .62f + Next()
                };
            }
            air = QinStageLayer.Create(_root, "Sky · stars / breath / hearth / far snow", DrawAir);
            foreground = QinStageLayer.Create(_root, "Wind · middle snow / near crystals", DrawFront);
            air.material = foreground.material = _paint.Weather;
        }

        public void Tick(float _time, bool _enabled, float _fall)
        {
            time = _time;
            _falling = Mathf.MoveTowards(_falling, _fall, Time.deltaTime * (_fall > _falling ? 1.7f : 4f));
            if (air.enabled != _enabled) air.enabled = foreground.enabled = _enabled;
            if (!_enabled) return;
            air.SetVerticesDirty();
            foreground.SetVerticesDirty();
        }

        private void DrawAir(QinStageLayer _layer)
        {
            for (int i = 0, count = _layer.Population(motion.farSnow); i < count; ++i) Snowfall(_layer, i, 0);
            for (int index = 0; index < motion.anchors.Length; index++)
            {
                QinStageMotion.Anchor a = motion.anchors[index];
                Vector2 center = follow(a);
                float phase = Mathf.Repeat(time / a.period + .381966f * index, 1);
                float angle = phase * TAU;
                float pulse = .5f + .5f * Mathf.Sin(angle);
                switch (a.role)
                {
                    case "star":
                    case "eye":
                        float shine = Mathf.Pow(pulse, 5);
                        _layer.Emit(Star, center, a.size * (.65f + .7f * shine), white, .12f + .87f * shine, .27f * Mathf.Cos(angle));
                        _layer.Emit(Halo, center, a.size * 2, ice, .34f * shine);
                        break;
                    case "gem":
                        _layer.Emit(Halo, center, a.size * (1.26f + .55f * pulse), new Color(.05f,.96f,1), .12f + .34f * pulse);
                        _layer.Emit(Star, center + new Vector2(-6, -13 + pulse*12), a.size * (.52f + .58f*pulse), white,
                            .07f + .84f*Mathf.Pow(pulse, 3), angle * .25f);
                        break;
                    case "lamp":
                        float flame = .32f + .116f * Mathf.Sin(angle) + .049f * Mathf.Sin(time * 7.4f + index)
                            + .041f * Mathf.Sin(time * 10.7f + 1.5f * index);
                        _layer.Emit(Halo, center, a.size * (1 + flame), warm, flame);
                        _layer.Emit(Star, center, a.size * .59f, new Color(1,.74f,.28f), .23f * pulse, 0, 1.56f);
                        break;
                    case "breath":
                    case "smoke":
                        bool breath = a.role == "breath";
                        for (int j = 0; j < 7; ++j)
                        {
                            // Short grouped exhalations, continuous buoyant chimney plumes.
                            float u = Mathf.Repeat(phase - j * (breath ? .035f : 1f / 7), 1) * (breath ? 2.07f : 1);
                            if (u >= 1) continue;
                            float bend = Mathf.Sin(time * 1.64f - 5.5f * u + j * .38f) * u;
                            float distance = a.size * u;
                            Vector2 offset = breath ? new Vector2(distance * 1.66f, -distance * (.28f + .52f*u) + bend*10)
                                : new Vector2(distance * .62f + bend * 13, -distance * (1.56f + .41f*u));
                            float alpha = Mathf.Sin(u * Mathf.PI) * (1 - .48f * u);
                            _layer.Emit(Vapour, center + offset, a.size * (.32f + 1.24f * u), white,
                                alpha * (breath ? .167f : .262f), .36f + .33f * bend, 1.33f, time * 2 + j);
                        }
                        break;
                    case "wisp":
                        for (int j = 0; j < 10; j++)
                        {
                            float u = Mathf.Repeat(phase + .1f*j, 1);
                            Vector2 p = center + new Vector2(a.size*(u + .22f*Mathf.Sin(6*u+j)), -1.24f*a.size*u);
                            _layer.Emit(Star, p, 11 + 9*u, ice, Mathf.Sin(Mathf.PI*u)*.69f, angle*.25f);
                        }
                        break;
                }
            }
        }

        private void DrawFront(QinStageLayer _layer)
        {
            for (int i = 0, count = _layer.Population(motion.middleSnow); i < count; ++i)
                Snowfall(_layer, motion.farSnow+i, 1);
            for (int i = 0, count = _layer.Population(motion.nearSnow); i < count; ++i)
                Snowfall(_layer, motion.farSnow+motion.middleSnow+i, 2);
        }

        private void Snowfall(QinStageLayer _layer, int _index, int _depth)
        {
            Flake f = flakes[_index];
            float spin = time * f.Flutter + f.Phase;
            float y = Mathf.Repeat(f.Y + time * f.Speed + 5 * Mathf.Sin(spin), 980) - 490;
            float gust = .82f * Mathf.Sin(.74f * time - y * .0017f) + .38f * Mathf.Sin(spin);
            float x = Mathf.Repeat(f.X + f.Wind * (.56f*time + gust), 1720) - 860;
            float alpha = _falling * (.65f + .21f * Mathf.Sin(spin * 1.4f)) * (_depth == 0 ? .75f : 1);
            if (_depth == 2 && _index % 3 == 0)
                _layer.Emit(Crystal, new Vector2(x, y), f.Size * 1.39f, white, alpha, spin, .8f + .2f*Mathf.Sin(spin));
            else
                _layer.Emit(Snow, new Vector2(x, y), f.Size, white, _depth == 2 ? alpha * .72f : alpha, .24f, .92f);
        }
    }
}
