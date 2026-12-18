using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace QinCanvasKit
{
    // One request per canvas, shared across all feedback layers. Only the decoded values survive.
    public sealed class QinStageCueBank
    {
        public const string WEB = "qin.fx.web";
        public const string NATIVE = "qin.fx.native";
#if UNITY_WEBGL
        private const string KEY = WEB;
#else
        private const string KEY = NATIVE;
#endif

        [Serializable]
        public sealed class Content
        {
            public int schema;
            public string key, source;
            public ArtDirection.Stroke[] strokes;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int QinStageFxOnline();
#endif
        private readonly string source;
        private ArtDirection bank;
        private bool requested, disposed;
        private AsyncOperationHandle<TextAsset> operation;

        public QinStageCueBank(string _source) { source = _source; }

        public static ArtDirection Decode(string _json, string _source, string _key)
        {
            if (string.IsNullOrEmpty(_source) || string.IsNullOrEmpty(_json) || _json.Length > 32768) return null;
            try
            {
                Content data = JsonUtility.FromJson<Content>(_json);
                if (data == null || data.schema != 1 || data.source != _source || data.key != _key ||
                    data.strokes == null || data.strokes.Length == 0 || data.strokes.Length > 64) return null;
                int total = 0;
                foreach (ArtDirection.Stroke item in data.strokes)
                {
                    if (item == null || item.count < 1 || item.count > 160 || (total += item.count) > 160 ||
                        !(item.seconds > 0 && item.seconds <= 120 && item.size > 0 && item.size <= 1600) ||
                        !Enum.IsDefined(typeof(QinStageFeedback.Cue), item.cue ?? "") ||
                        string.IsNullOrEmpty(item.color) || item.color.Length != 6) return null;
                    switch (item.shape)
                    {
                        case "bubble": case "note": case "pulse": case "ribbon": case "spark": case "petal": break;
                        default: return null;
                    }
                }
                ArtDirection result = new ArtDirection { strokes = data.strokes };
                result.Bind();
                return result;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is FormatException || ex is OverflowException)
            {
                return null;
            }
        }

        public ArtDirection ForCue(string _cue)
        {
            if (disposed) return null;
            if (!requested)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                // Remain eligible for the next real cue after a reconnect.
                if (QinStageFxOnline() == 0) return null;
#endif
                requested = true;
                Debug.Log($"[QinStageFx] address=request key={KEY} cue={_cue}");
                try
                {
                    operation = Addressables.LoadAssetAsync<TextAsset>(KEY);
                    operation.Completed += Complete;
                }
                catch (Exception ex)
                {
                    Release();
                    Debug.LogWarning($"[QinStageFx] address=fallback reason={ex.GetType().Name}");
                }
            }
            return bank != null && bank.HasCue(_cue) ? bank : null;
        }

        private void Complete(AsyncOperationHandle<TextAsset> _result)
        {
            if (disposed) return;
            try
            {
                if (_result.Status == AsyncOperationStatus.Succeeded && _result.Result)
                    bank = Decode(_result.Result.text, source, KEY);
            }
            finally { Release(); }
            Debug.Log(bank == null ? "[QinStageFx] address=fallback" : "[QinStageFx] address=ready released=1");
        }

        private void Release()
        {
            if (!operation.IsValid()) return;
            operation.Completed -= Complete;
            Addressables.Release(operation);
            operation = default;
        }

        public void Dispose()
        {
            disposed = true;
            bank = null;
            Release();
        }
    }
}
