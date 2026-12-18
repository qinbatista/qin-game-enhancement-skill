using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

namespace QinCanvasKit
{
    // Bound to a single canvas. Neither the wallet nor the scene clock waits on an optional effect.
    [DisallowMultipleComponent]
    public sealed class QinStageFxRuntime : MonoBehaviour
    {
        [Serializable]
        private sealed class Profile
        {
            public int schema, maxQuads, density;
            public string source;
            public ArtDirection.Stroke[] strokes;
        }

        private ArtDirection art;
        private QinStageCueBank cues;

        public ArtDirection SelectCue(string _cue)
        {
            if (!Expanded || Reduced) return null;
            if (cues != null) return cues.ForCue(_cue);
            return art != null && art.HasCue(_cue) ? art : null;
        }

        private void OnDestroy() => cues?.Dispose();
        private string source;
        private int density = 100;
        public bool Reduced { get; set; }
        public bool Expanded { get; private set; } = true;
        public int MaxQuads { get; private set; } = 1024;
        public int Population(int _count) => Mathf.Max(0,(_count*density+99)/100);

        public static bool Eligible(int _hint, int _texture, int _shader) =>
            _hint == 1 && _texture >= 8192 && _shader >= 30;

        public void Configure(QinStageMotion _motion)
        {
            cues?.Dispose();
            art = _motion.direction;
            source = _motion.sourceSha ?? string.Empty;
            cues = Application.isPlaying && art != null && source.Length > 0 ? new QinStageCueBank(source) : null;
#if UNITY_WEBGL && !UNITY_EDITOR
            UseParticles("initial");
#endif
        }

        public void UseParticles(string _reason)
        {
            Expanded = false;
            MaxQuads = 96;
            density = 25;
            if (art != null) art.strokes = Array.Empty<ArtDirection.Stroke>();
            Announce(_reason);
        }

        public bool TryActivate(string _json)
        {
            if (string.IsNullOrEmpty(_json) || _json.Length > 32768) return false;
            try
            {
                Profile candidate = JsonUtility.FromJson<Profile>(_json);
                if (candidate == null || candidate.schema != 1 || candidate.source != source ||
                    candidate.maxQuads < 128 || candidate.maxQuads > 1536 ||
                    candidate.density < 40 || candidate.density > 100 || candidate.strokes == null ||
                    candidate.strokes.Length > 64 || (art == null && candidate.strokes.Length > 0)) return false;
                int total = 0;
                foreach (ArtDirection.Stroke stroke in candidate.strokes)
                {
                    if (stroke == null || stroke.count < 1 || stroke.count > 160 ||
                        !(stroke.seconds > 0 && stroke.seconds <= 120) || !(stroke.size > 0 && stroke.size <= 1600)
                        || string.IsNullOrEmpty(stroke.color) || stroke.color.Length != 6) return false;
                    total += stroke.count;
                    if (total > 160) return false;
                    stroke.pigment = QinCanvasHost.Tint(stroke.color);
                }
                if (art != null) art.strokes = candidate.strokes;
                density = candidate.density;
                MaxQuads = candidate.maxQuads;
                Expanded = true;
                Announce("profile");
                return true;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is FormatException || ex is OverflowException)
            {
                return false;
            }
        }

        private float pending, budget;
        private float elapsed;
        private int draws;
        private float idlePeriod = 1f/30f;

        // Adapt the cost of background work, independently of the input and reel clocks.
        private void SampleCadence(float _seconds)
        {
            if (Expanded || _seconds <= 0 || _seconds >= 1)
            {
                elapsed = 0;
                draws = 0;
                return;
            }
            elapsed += _seconds;
            draws++;
            if (elapsed < 1.5f) return;
            float fps = draws/elapsed;
            if (fps < 24) idlePeriod = 1f/15f;
            else if (fps < 40) idlePeriod = 1f/20f;
            else if (fps >= 48) idlePeriod = 1f/30f;
            elapsed = 0;
            draws = 0;
        }

        // Limit only idle mesh rebuilds. Keep the simulation clock and every input tick.
        public bool RefreshScenery(float _seconds, bool _idle, out float _step)
        {
            pending += _seconds;
            budget += _seconds;
            _step = pending;
            SampleCadence(_seconds);
            if (!Expanded && _idle && _seconds > 0)
            {
                if (budget + .0001f < idlePeriod) return false;
                budget = Mathf.Max(0, budget - idlePeriod);
                if (budget >= idlePeriod) budget = 0;
            }
            else budget = 0;
            pending = 0;
            return true;
        }

        // Consecutive slow windows only. Background tabs, long pauses and the review clock
        // are not GPU measurements. A downgrade lasts until the next player instance.
        private float window, stalled;
        private int frames, slow;
        public bool Measure(float _seconds, bool _active)
        {
            if (!_active || _seconds <= 0 || _seconds >= 1f)
            {
                window = stalled = 0;
                frames = slow = 0;
                return false;
            }
            // A device running at 3 fps still supplies valid foreground samples.
            // A single long frame cannot trip the three consecutive windows.
            if (_seconds >= .1f) stalled += _seconds;
            window += _seconds;
            frames++;
            if (window < 2) return false;
            // Repeated hitches can consume most of the time even with an acceptable mean.
            slow = frames < window*22 || stalled >= window*.35f ? slow+1 : 0;
            window = stalled = 0;
            frames = 0;
            return slow >= 3;
        }

        private void Announce(string _reason)
        {
            string renderer = Expanded ? "vfx" : "particle";
            Debug.Log($"[QinStageFx] renderer={renderer} reason={_reason} cap={MaxQuads} density={density}");
#if UNITY_WEBGL && !UNITY_EDITOR
            QinStageFxReport(renderer,_reason,MaxQuads,density);
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int QinStageFxHint();
        [DllImport("__Internal")] private static extern void QinStageFxRequest();
        [DllImport("__Internal")] private static extern int QinStageFxState();
        [DllImport("__Internal")] private static extern string QinStageFxTake();
        [DllImport("__Internal")] private static extern void QinStageFxReport(string _mode, string _reason, int _cap, int _density);

        private IEnumerator Start()
        {
            // Defer work until after the first playable paint and the saved preferences.
            yield return null;
            yield return null;
            if (!Eligible(QinStageFxHint(),SystemInfo.maxTextureSize,SystemInfo.graphicsShaderLevel))
            {
                Announce("capability");
                yield break;
            }
            if (Reduced) Announce("reduced");
            while (Reduced) yield return null;
            QinStageFxRequest();
            float until = Time.realtimeSinceStartup+3;
            while (QinStageFxState()==0 && Time.realtimeSinceStartup<until) yield return null;
            if (QinStageFxState()!=1 || !TryActivate(QinStageFxTake()))
            {
                Announce("unavailable");
                yield break;
            }
            while (Expanded)
            {
                yield return null;
                if (Measure(Time.unscaledDeltaTime,!Reduced && Application.isFocused && Time.timeScale>0))
                    UseParticles("frame-budget");
            }
        }
#endif
    }
}
