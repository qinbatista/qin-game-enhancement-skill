using System;
using UnityEngine;
using UnityEngine.UI;

namespace QinCanvasKit
{
    // One mesh at each painter's depth. Particle coordinates use the same
    // +Y-down, centred 1600 x 900 space as QinCanvasHost; no input surface.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class QinStageLayer : MaskableGraphic
    {
        public enum Shape { Halo, Star, Snow, Ring, Crystal, Vapour, Disc }
        public int QuadCount { get; private set; }
        public Action<QinStageLayer> Paint;
        private VertexHelper buffer;
        private QinStageFxRuntime runtime;
        public bool Expanded => !runtime || runtime.Expanded;
        public ArtDirection SelectCue(string _cue, ArtDirection _preview) =>
            runtime ? runtime.SelectCue(_cue) : _preview != null && _preview.HasCue(_cue) ? _preview : null;

        public int Population(int _count) => runtime ? runtime.Population(_count) : _count;

        public static QinStageLayer Create(Transform _parent, string _name, Action<QinStageLayer> _paint)
        {
            RectTransform rect = QinCanvasHost.Node(_parent, _name, 0, 0, 1600, 900);
            QinStageLayer layer = rect.gameObject.AddComponent<QinStageLayer>();
            layer.raycastTarget = false;
            layer.material = QinStageMaterials.Particles;
            layer.runtime = _parent.GetComponentInParent<QinStageFxRuntime>();
            layer.Paint = _paint;
            return layer;
        }

        protected override void OnPopulateMesh(VertexHelper _mesh)
        {
            _mesh.Clear();
            QuadCount = 0;
            buffer = _mesh;
            Paint?.Invoke(this);
            buffer = null;
        }

        public void Emit(Shape _shape, Vector2 _at, float _size, Color _tint, float _alpha,
            float _angle = 0, float _aspect = 1, float _phase = 0)
        {
            if (_alpha < .004f || _size < .1f || QuadCount >= (runtime ? runtime.MaxQuads : 1024)) return;
            bool compact = !Expanded;
            if (compact && _shape == Shape.Halo && _size > 190) _size = 190;
            float scale = _size * .5f;
            float x = scale * Mathf.Cos(_angle);
            float y = scale * Mathf.Sin(_angle);
            Vector2 center = new Vector2(_at.x, -_at.y);
            Vector2 right = new Vector2(x, y) * _aspect;
            Vector2 up = new Vector2(-y, x);
            UIVertex vertex = UIVertex.simpleVert;
            _tint.a = Mathf.Clamp01(_alpha);
            vertex.color = _tint;
            bool soft = compact && (_shape == Shape.Snow || _shape == Shape.Vapour || _shape == Shape.Crystal);
            vertex.uv1 = new Vector4(soft ? -1 : (float)_shape, _phase, 0, 0);
            int start = buffer.currentVertCount;
            vertex.position = center - right - up;
            vertex.uv0 = Vector4.zero;
            buffer.AddVert(vertex);
            vertex.position = center - right + up;
            vertex.uv0 = new Vector4(0, 1, 0, 0);
            buffer.AddVert(vertex);
            vertex.position = center + right + up;
            vertex.uv0 = new Vector4(1, 1, 0, 0);
            buffer.AddVert(vertex);
            vertex.position = center + right - up;
            vertex.uv0 = new Vector4(1, 0, 0, 0);
            buffer.AddVert(vertex);
            buffer.AddTriangle(start, start + 1, start + 2);
            buffer.AddTriangle(start + 2, start + 3, start);
            QuadCount++;
        }
    }
}
