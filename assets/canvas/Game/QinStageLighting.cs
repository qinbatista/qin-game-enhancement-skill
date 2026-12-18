using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace QinCanvasKit
{
    // One clock per board. Only a settled payout starts a thaw. Highlighting a line cannot start another.
    public sealed class SnowCycle
    {
        private readonly float _seconds;
        private readonly decimal _big;
        private readonly bool _onlyBig;
        private float _start, _melt, _delay, _duration;
        public bool Major { get; private set; }
        public float Depth { get; private set; }
        public float Fall => _melt > 0 || _delay > 0 ? 0 : 1;
        public float Pulse => _duration > 0 ? Mathf.Clamp01(_melt / _duration) : 0;

        public SnowCycle(QinStageMotion _motion)
        {
            _seconds = _motion.snowSeconds;
            _onlyBig = _motion.snowOnlyBig;
            _big = _motion.bigWinMultiple > 0 ? (decimal)_motion.bigWinMultiple : 10m;
        }

        public void Award(decimal _payout, decimal _stake, bool _reduced)
        {
            if (_payout <= 0 || _seconds <= 0) return;
            bool major = _stake > 0 && _payout >= _big * _stake;
            if (_onlyBig && !major) return;
            Major = major;
            _start = Depth;
            _duration = Major ? 1.18f : .74f;
            _melt = _reduced ? 0 : _duration;
            if (_reduced) Depth = 0;
            _delay = Major ? 3.2f : .8f;
        }

        public void SettleImmediately()
        {
            if (_melt <= 0) return;
            _melt = 0;
            Depth = 0;
        }

        public void Step(float _dt)
        {
            if (_seconds <= 0 || _dt <= 0) return;
            float spent = Mathf.Min(_melt, _dt);
            if (spent > 0)
            {
                _melt -= spent;
                Depth = _start * Mathf.SmoothStep(0, 1, Pulse);
                _dt -= spent;
            }
            spent = Mathf.Min(_delay, _dt);
            _delay -= spent;
            Depth = Mathf.Clamp01(Depth + (_dt - spent) / _seconds);
        }
    }

    // Only images previously drawn by the game's Glint material participate. Text and hit areas stay intact.
    public sealed class QinStageLighting : IDisposable
    {
        private static readonly int Normal = Shader.PropertyToID("_NormalTex");
        private static readonly int Sun = Shader.PropertyToID("_Sun");
        private static readonly int Lamp = Shader.PropertyToID("_Lamp");
        private static readonly int Depth = Shader.PropertyToID("_SnowDepth");
        private static readonly int Thaw = Shader.PropertyToID("_Thaw");
        private static readonly int Seconds = Shader.PropertyToID("_MotionSeconds");
        private static readonly int Accent = Shader.PropertyToID("_Accent");
        private static readonly int Energy = Shader.PropertyToID("_Energy");
        private readonly Dictionary<Texture, Material> _cache = new Dictionary<Texture, Material>();
        private readonly List<RawImage> _images = new List<RawImage>();
        private readonly QinStageMaterials _paint;
        private readonly Material _bake;
        private readonly QinStageMotion.Anchor _lamp;
        private readonly Func<QinStageMotion.Anchor,Vector2> _follow;
        private readonly QinStageSkin _skin;
        public SnowCycle Snow { get; private set; }
        public bool Enabled { get; private set; }
        public long TextureBytes { get; private set; }
        public int NormalCount => _cache.Count;
        public float Falling => Enabled ? Snow.Fall : 1;
        public bool HasLamp => _lamp != null || _paint.Motion.direction?.HasFill == true;
        // Optional receiving-game response. Shared light materials stay private to this scene.
        public Action<Material> ApplyResponse { get; set; }
        public float Deposit { get; set; } = 1;
        public float AccumulationRate { get; set; } = 1;

        public QinStageLighting(Transform _root, QinStageMaterials _materials, QinStageSkin _art, Func<QinStageMotion.Anchor, Vector2> _locate)
        {
            _paint = _materials;
            _skin = _art;
            _follow = _locate;
            _bake = new Material(QinStageMaterials.Require("NormalBake"));
            Snow = new SnowCycle(_paint.Motion);
            foreach (QinStageMotion.Anchor anchor in _paint.Motion.anchors)
            {
                if (anchor.role != "lamp") continue;
                if (OnLantern(_skin,anchor))
                {
                    _lamp = anchor;
                    break;
                }
                if (_lamp == null || anchor.size > _lamp.size) _lamp = anchor;
            }
            foreach (RawImage image in _root.GetComponentsInChildren<RawImage>(true))
                if (image.material == _paint.Glint && image.name != "animation-arrow" && image.name != "animation-needle")
                    _images.Add(image);
        }

        public static bool OnLantern(QinStageSkin _art, QinStageMotion.Anchor _anchor)
        {
            if (_art == null || !_art.Parts.TryGetValue("animation-lantern",out QinStageSkin.Part lamp)) return false;
            float[] rect = lamp.region;
            return _anchor.x >= rect[0]*1600 && _anchor.x <= (rect[0]+rect[2])*1600 &&
                _anchor.y >= rect[1]*900 && _anchor.y <= (rect[1]+rect[3])*900;
        }

        private bool Receives(Texture _texture) => _texture && (_paint.Motion.direction == null || _paint.Motion.direction.Lit(_texture.name));

        public void Switch(bool _enabled)
        {
            if (Enabled == _enabled) return;
            Enabled = _enabled;
            if (_enabled && _skin != null)
            {
                // Prime symbols outside the spinning loop. Repeated icons share both resources.
                foreach (QinStageSkin.Part source in _skin.Symbols)
                    if (source != null && Receives(source.texture)) GetSurface(source.texture);
            }
            Bind();
            if (!_enabled) ReleaseSurfaces();
        }

        private void Bind()
        {
            foreach (RawImage image in _images)
            {
                Texture source = image.texture;
                Material target = Enabled && Receives(source) ? GetSurface(source) : _paint.Glint;
                if (image.material != target) image.material = target;
            }
        }

        private Material GetSurface(Texture _source)
        {
            if (_cache.TryGetValue(_source, out Material existing)) return existing;
            string id = _source.name;
            bool frame = id == "frame";
            bool character = id == "animation-fox" || id == "animation-tail";
            int limit = frame ? 768 : character || id == "hud" || id.StartsWith("animation-", StringComparison.Ordinal) || _skin == null ? 512 : 256;
            float ratio = Mathf.Min(1, (float)limit / Mathf.Max(_source.width,_source.height));
            int w = Mathf.Max(1, Mathf.RoundToInt(_source.width * ratio));
            int h = Mathf.Max(1, Mathf.RoundToInt(_source.height * ratio));
            // Keep the original normal grid's spacing AND centre when dropping empty rows.
            float normalY = 1f;
            if (id == "hud" && _skin != null && _skin.Parts.TryGetValue(id, out var hud) && hud.FullRows > 0)
            {
                int full = Mathf.Max(1, Mathf.RoundToInt(hud.FullRows * ratio));
                if ((full - h) % 2 != 0) ++h;
                normalY = (float)_source.height / hud.FullRows * full / h;
            }
            RenderTexture map = new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
            {
                name = "Normal · " + id, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                useMipMap = false, autoGenerateMips = false
            };
            Material surface = new Material(QinStageMaterials.Require("SurfaceLight"));
            ArtDirection art = _paint.Motion.direction;
            if (_skin != null) surface.SetFloat("_Sweep", 0);
            if (art != null)
            {
                surface.SetFloat("_KeyLight", art.intensity);
                surface.SetFloat("_Caustics", art.caustics);
                surface.SetColor("_KeyTint", QinCanvasHost.Tint(art.keyColor));
                if (art.HasFill) surface.SetColor("_FillTint", QinCanvasHost.Tint(art.fillColor));
            }
            surface.SetTexture(Normal, map);
            surface.SetFloat("_NormalY", normalY);
            surface.SetFloat("_Relief", _paint.Motion.normalStrength * (character ? .32f : 1));
            surface.SetFloat("_SnowMask", character || id == "hud" || id == "side" || id == "animation-lantern" ? 0 : frame ? .90f : 1);
            _cache.Add(_source, surface);
            TextureBytes += w * h * 4L;
            Bake(_source, map);
            return surface;
        }

        private void Bake(Texture _source, RenderTexture _map)
        {
            RenderTexture old = RenderTexture.active;
            try
            {
                if (!_map.Create()) throw new InvalidOperationException("Could not allocate " + _map.name);
                float span = _source.name == "frame" ? .032f : _skin == null ? .036f : .177f;
                float sampleY = 1f / _cache[_source].GetFloat("_NormalY");
                _bake.SetVector("_Step", new Vector4(1f / _map.width,sampleY / _map.height,span,sampleY - 1f));
                Graphics.Blit(_source, _map, _bake, 0);
            }
            finally { RenderTexture.active = old; }
        }

        public void Tick(float _time, float _delta)
        {
            Snow.Step(Snow.Pulse > 0 ? _delta : _delta * AccumulationRate);
            if (!Enabled) return;
            Bind();
            float energy = _paint.Glint.GetFloat(Energy);
            float accent = _paint.Glint.GetFloat(Accent);
            float t = _time;
            Vector4 key = new Vector4(.82f * Mathf.Sin(.91f*t - .95f), .68f, .59f + .12f*Mathf.Cos(1.05f*t), 0);
            ArtDirection art = _paint.Motion.direction;
            if (art != null)
                key = new Vector4((art.keyX-800)/800 + art.sway*Mathf.Sin(t*2*Mathf.PI/art.period),
                    (450-art.keyY)/450, .62f, 0);
            Vector4 lamp = Vector4.zero;
            if (art != null && art.HasFill)
                lamp = new Vector4(art.fillX - 800, 450 - art.fillY, art.fillRadius,
                    art.fillIntensity * (1 + .075f * Mathf.Sin(t*5.21f) + .045f * Mathf.Sin(t*9.07f)));
            else if (_lamp != null)
            {
                Vector2 origin = _follow(_lamp);
                lamp = new Vector4(origin.x, -origin.y, Mathf.Max(360, _lamp.size*4.3f), 1.1f+.15f*Mathf.Sin(t*4.7f));
            }
            float wave = Snow.Pulse;
            Vector4 thaw = new Vector4(Mathf.Lerp(565,-565,wave), 36, energy*Mathf.Sin(Mathf.PI*wave)*(Snow.Major ? 1.85f : 1.05f),wave);
            foreach (KeyValuePair<Texture, Material> entry in _cache)
            {
                Material pass = entry.Value;
                RenderTexture map = (RenderTexture)pass.GetTexture(Normal);
                if (!map.IsCreated()) Bake(entry.Key, map);
                pass.SetVector(Sun, key);
                pass.SetVector(Lamp, lamp);
                pass.SetVector(Thaw, thaw);
                pass.SetFloat(Depth,Snow.Depth * Mathf.Clamp01(Deposit));
                pass.SetFloat(Seconds, _time);
                pass.SetFloat(Energy,energy);
                pass.SetFloat(Accent,accent);
                ApplyResponse?.Invoke(pass);
            }
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        // The review clock is independent of the gameplay capture.
        public void ResetReviewSnow() => Snow = new SnowCycle(_paint.Motion);

        // Isolate one term on every material at a fixed scene time.
        public void Isolate(string _key, bool _mute)
        {
            foreach (Material pass in _cache.Values)
            {
                if (_key == "Normals")
                {
                    string name = pass.GetTexture(Normal).name;
                    bool character = name.EndsWith("animation-fox",StringComparison.Ordinal) || name.EndsWith("animation-tail",StringComparison.Ordinal);
                    pass.SetFloat("_Relief",_mute ? 0 : _paint.Motion.normalStrength*(character ? .32f : 1));
                }
                if (_key == "KeyLight") pass.SetFloat("_KeyLight",_mute ? 0 : 1);
                if (_key == "PointLight" && _mute) pass.SetVector(Lamp,Vector4.zero);
                if (_key == "SnowCover" && _mute) pass.SetFloat(Depth,0);
            }
        }

#endif

        private void ReleaseSurfaces()
        {
            foreach (Material pass in _cache.Values)
            {
                RenderTexture map = (RenderTexture)pass.GetTexture(Normal);
                map.Release();
                QinStageMaterials.Release(map);
                QinStageMaterials.Release(pass);
            }
            _cache.Clear();
            TextureBytes = 0;
        }

        public void Dispose()
        {
            ReleaseSurfaces();
            QinStageMaterials.Release(_bake);
        }
    }
}
