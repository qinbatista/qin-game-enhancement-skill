using UnityEngine;
using static QinCanvasKit.QinStageLayer.Shape;

namespace QinCanvasKit
{
    // Ring buffer of event origins. The GPU draws the shapes, while elapsed
    // time determines flight, rebounds and removal. A vault owns its own layer.
    public sealed class QinStageFeedback
    {
        public enum Cue { Stop, Pay, Land, Upgrade, Collect, Prize, Spin }
        private struct Event
        {
            public Cue Kind;
            public Vector2 Point, End, Rest;
            public float Started;
            public Transform Coin;
            public bool Active, Portable;
            public ArtDirection Bank;
        }

        private readonly Event[] events = new Event[64];
        public QinStageLayer Layer { get; }
        private int next;
        private bool updating;
        private QinStageParticleBurst burst;
        private float time;
        private readonly bool vault;
        private readonly bool picture;
        private readonly ArtDirection direction;
        private static readonly string[] Names = System.Enum.GetNames(typeof(Cue));
        private static readonly Color gold = new Color(1, .67f, .18f);
        private static readonly Color frost = new Color(.32f, .94f, 1);
        private static readonly Color jade = new Color(.15f, 1, .59f);
        private const float TAU = 2 * Mathf.PI;

        public QinStageFeedback(Transform _parent, bool _vault, bool _picture, ArtDirection _direction)
        {
            vault = _vault;
            picture = _picture;
            direction = _direction;
            Layer = QinStageLayer.Create(_parent, _vault ? "Vault · land / raise / payout" : "Play · stop / pay / collect", Draw);
        }


        public void Add(Cue _kind, Vector2 _origin, Vector2 _target = default, Transform _coin = null)
        {
            if (_coin)
            {
                for (int i = 0; i < events.Length; ++i)
                    if (events[i].Coin == _coin)
                    {
                        ResetCoin(events[i]);
                        events[i] = default;
                    }
            }
            // Latch this cue at emission. A late download must never replay a hit.
            ArtDirection selected = picture ? Layer.SelectCue(Names[(int)_kind], direction) : null;
            bool portable = !Layer.Expanded || (picture && selected == null);
#if UNITY_EDITOR || DEVELOPMENT_BUILD || QIN_CUE_AUDIT
            if (picture) Debug.Log($"[QinStageFx] event={_kind} route={(portable ? "portable" : "local")}");
#endif
            if (portable && _kind != Cue.Collect)
            {
                if (burst == null) burst = new QinStageParticleBurst(Layer.transform);
                burst.Emit(_kind,_origin,_kind == Cue.Prize || _kind == Cue.Upgrade ? gold : frost);
            }
            updating = true;
            ResetCoin(events[next]);
            events[next] = new Event { Active = true, Bank = selected, Portable = portable, Kind = _kind, Point = _origin, End = _target,
                Rest = _coin ? (Vector2)_coin.localPosition : default, Started = Time.time, Coin = _coin };
            next = (next + 1) % events.Length;
        }

        private static void ResetCoin(Event _event)
        {
            if (!_event.Coin) return;
            _event.Coin.localPosition = _event.Rest;
            _event.Coin.localScale = Vector3.one;
        }

        public void Clear()
        {
            for (int i = 0; i < events.Length; i++)
            {
                ResetCoin(events[i]);
                events[i] = default;
            }
            burst?.Step(0,false);
            updating = false;
            next = 0;
            Layer.SetVerticesDirty();
        }

        public void Tick(bool _enabled)
        {
            if (Layer.enabled != _enabled) Layer.enabled = _enabled;
            if (!updating) return;
            time = Time.time;
            burst?.Step(Time.deltaTime,_enabled);
            updating = burst != null && burst.Alive;
            for (int i = 0; i < events.Length; i++)
            {
                Event e = events[i];
                if (!e.Active) continue;
                float u = time - e.Started;
                if (!_enabled || u > 1.5f)
                {
                    events[i] = default;
                    ResetCoin(e);
                    continue;
                }
                updating = true;
                if (e.Coin)
                {
                    // A new coin lands from above the board. An upgrade swells in place.
                    float amplitude = e.Kind == Cue.Upgrade ? .28f : -.52f;
                    float scale = 1 + amplitude * Mathf.Exp(-10*u) * Mathf.Cos(18*u);
                    e.Coin.localScale = Vector3.one * scale;
                    if (e.Kind == Cue.Land)
                        e.Coin.localPosition = e.Rest + Vector2.up * (36 * Mathf.Exp(-12*u) * Mathf.Cos(u*17));
                }
            }
            if (_enabled) Layer.SetVerticesDirty();
        }

        private void Draw(QinStageLayer _layer)
        {
            burst?.Draw(_layer);
            for (int i = 0; i < events.Length; ++i)
            {
                Event e = events[i];
                if (!e.Active) continue;
                float age = time - e.Started - (e.Kind == Cue.Land ? .09f : 0);
                if (age < 0) continue;
                Vector2 p = e.Point;
                if (e.Portable && e.Kind != Cue.Collect)
                {
                    if (age < .45f && (e.Kind == Cue.Pay || e.Kind == Cue.Land || e.Kind == Cue.Prize))
                        Ripple(_layer,p,e.Kind == Cue.Prize ? gold : frost,age/.45f,74);
                    continue;
                }
                if (e.Bank != null)
                {
                    e.Bank.Paint(_layer, Names[(int)e.Kind], age, p, e.End);
                    continue;
                }
                switch (e.Kind)
                {
                    case Cue.Collect:
                        for (int j = 0; j < 13; ++j)
                        {
                            float u = (age - .011f * j) / .65f;
                            if (u < 0 || u >= 1) continue;
                            Vector2 at = Vector2.Lerp(p, e.End, u*u*(3-2*u));
                            at.y -= 184 * Mathf.Sin(Mathf.PI * u);
                            float trail = (1 - j / 13f) * Mathf.Clamp01((1-u)*9);
                            _layer.Emit(j == 0 ? Star : Halo, at, j == 0 ? 61 : 29, j == 0 ? Color.white : frost, trail, 4*u);
                        }
                        if (age >= .65f) Ripple(_layer, e.End, frost, (age-.65f)/.56f, 96);
                        break;
                    case Cue.Stop:
                        if (age > .47f) break;
                        float fall = age / .47f;
                        _layer.Emit(Star, p, 45, frost, .8f * (1-fall), 0, 4);
                        for (int j = 0; j < 12; ++j)
                        {
                            float direction = Mathf.Cos(j * 2.4f);
                            Vector2 at = p + new Vector2(direction * (26 + 55*fall),
                                -fall * (74 + 48 * Mathf.Sin(j * 8)) + fall * fall * 63);
                            _layer.Emit(Snow, at, 4 + j%4, frost, .87f * (1-fall));
                        }
                        break;
                    case Cue.Prize:
                        Shower(_layer, age, p, gold, vault ? 47 : 20, true);
                        break;
                    case Cue.Spin:
                        Ripple(_layer, p, frost, age / .44f, 241);
                        break;
                    default:
                        bool raise = e.Kind == Cue.Upgrade;
                        Color tint = raise ? jade : gold;
                        Ripple(_layer, p, tint, age / .52f, e.Kind == Cue.Pay ? 169 : 153);
                        Shower(_layer, age, p, tint, raise ? 12 : 9, false);
                        break;
                }
            }
        }

        private static void Ripple(QinStageLayer _layer, Vector2 _at, Color _tone, float _unit, float _size)
        {
            if (_unit >= 1 || _unit < 0) return;
            float outwards = 1 - (1-_unit)*(1-_unit);
            _layer.Emit(Ring, _at, _size * (.58f + .58f * outwards), _tone, .93f * (1-_unit));
            _layer.Emit(Halo, _at, _size * 1.37f, _tone, .055f * (1-_unit));
            _layer.Emit(Star, _at + new Vector2(-_size*.29f, -_size*.31f), 54, Color.white, .8f * (1-_unit), 0, 1.55f);
        }

        private void Shower(QinStageLayer _layer, float _age, Vector2 _at, Color _color, int _count, bool _prize)
        {
            for (int j = 0; j < _count; ++j)
            {
                float angle = j * 2.39996f;
                float a = _age - .034f * (j%5);
                if (a < 0) continue;
                float u = a / (_prize ? 1.27f : .72f);
                if (u >= 1) continue;
                float fade = Mathf.Clamp01((1-u)*3.2f) * Mathf.Clamp01(u*10);
                float radius = 58 + u * (39 + 23*Mathf.Cos(j*6.84f));
                Vector2 pos;
                if (_prize)
                {
                    float width = vault ? 590 : picture ? 182 : 156;
                    float jump = (vault ? 730 : 422) * (.67f + .35f * Mathf.Cos(angle * 3));
                    pos = _at + new Vector2(width*u*Mathf.Sin(angle), u*(u*jump*1.26f-jump));
                    _layer.Emit(Disc, pos, vault ? 32 : 22, Color.white, fade, a*3+j, .11f + .89f * Mathf.Abs(Mathf.Cos(a*10+j)));
                }
                else
                {
                    pos = _at + new Vector2(radius * Mathf.Cos(angle), radius * Mathf.Sin(angle) + (65*u - 48)*u);
                    _layer.Emit(j%3 == 0 ? Star : Snow, pos, j%3 == 0 ? 34 : 8, _color, fade, angle + TAU*u*.25f);
                }
            }
        }
    }
}
