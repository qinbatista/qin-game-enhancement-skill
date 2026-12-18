using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace QinCanvasKit
{
    // The full, native PNG is kept. Position its visible centre using Qin's alpha bounds.
    public sealed class QinStageSkin
    {
        [Serializable]
        public sealed class Catalog
        {
            public string sourceSha;
            public Part[] parts;
        }

        [Serializable]
        public sealed class Part
        {
            public string name, id, sha, animationId, clip, target;
            public string effectType, effectId, resource, shader, property;
            public float[] region;
            public int width, height;
            public int left, top, right, bottom;
            [NonSerialized] public Texture2D texture;

            public Vector2 Center => new Vector2((left + right) * .5f / width, 1f - (top + bottom) * .5f / height);

            // The importer only removes symmetric, empty quarters of eligible horizontal HUD strips.
            public int FullRows
            {
                get
                {
                    if (name != "hud" || !texture) return 0;
                    int full = Mathf.RoundToInt((float)texture.width * height / width);
                    return full >= 4 && texture.height == full - 2 * (full / 4) ? full : 0;
                }
            }

            public void Fit(RawImage _image, float _width, float _height, bool _stretch)
            {
                float w = right - left;
                float h = bottom - top;
                float x = _width / w;
                float y = _height / h;
                if (!_stretch) x = y = Mathf.Min(x, y);
                _image.texture = texture;
                Vector2 pivot = Center;
                int full = FullRows;
                float fraction = full > 0 ? (float)texture.height / full : 1f;
                if (full > 0) pivot.y = .5f + (pivot.y - .5f) / fraction;
                _image.rectTransform.pivot = pivot;
                _image.rectTransform.sizeDelta = new Vector2(x * width, y * height * fraction);
                _image.enabled = true;
            }
        }

        private readonly Dictionary<string, Part> parts = new Dictionary<string, Part>();
        public readonly Part[] Symbols = new Part[10];
        public int Count => parts.Count;
        public IReadOnlyDictionary<string, Part> Parts => parts;
        private readonly QinStageMaterials paint;

        public QinStageSkin(string _source, QinStageMaterials _paint)
        {
            paint = _paint;
            TextAsset json = Resources.Load<TextAsset>("Skin/catalog");
            if (!json) throw new InvalidOperationException("Missing Skin/catalog.json");
            Catalog catalog = JsonUtility.FromJson<Catalog>(json.text);
            if (catalog.sourceSha != _source || catalog.parts == null)
                throw new InvalidOperationException("Artwork and profile refer to different originals");
            foreach (Part item in catalog.parts)
            {
                bool tagged = item.name.StartsWith("shader-", StringComparison.Ordinal) ||
                    item.name.StartsWith("vfx-", StringComparison.Ordinal);
                string key = "Skin/" + item.name;
                if (tagged != !string.IsNullOrEmpty(item.effectId) ||
                    (tagged && (item.resource != key || item.effectId != item.name)))
                    throw new InvalidOperationException("Invalid effect key " + item.name);
                bool joint = item.name.StartsWith("animation-", StringComparison.Ordinal);
                if (joint && (item.animationId != item.name || item.effectType != "animation" || item.resource != key ||
                    string.IsNullOrEmpty(item.clip) || item.region?.Length != 4))
                    throw new InvalidOperationException("Invalid animation ID " + item.name);
                item.texture = Resources.Load<Texture2D>(tagged || joint ? item.resource : key);
                if (!item.texture || item.left < 0 || item.top < 0 || item.right > item.width ||
                    item.bottom > item.height || item.left >= item.right || item.top >= item.bottom)
                    throw new InvalidOperationException("Invalid component " + item.name);
                if (tagged) paint.BindEffect(item);
                parts.Add(item.name, item);
            }
            for (int i = 0; i < Symbols.Length; i++) parts.TryGetValue("symbol-" + i, out Symbols[i]);
            Debug.Log($"[Skin] parts={Count} source={_source}");
        }

        public RawImage Place(Transform _parent, string _name, float _x, float _y, float _w, float _h)
        {
            if (!parts.TryGetValue(_name, out Part part)) return null;
            RawImage image = QinCanvasHost.Node(_parent, _name, _x, _y, _w, _h).gameObject.AddComponent<RawImage>();
            image.material = _name == "background" ? (paint.Aurora ? paint.Aurora : QinStageMaterials.Canvas) : paint.Glint;
            image.raycastTarget = false;
            part.Fit(image, _w, _h, _name != "spin");
            return image;
        }
    }
}
