using UnityEngine;
using UnityEngine.UI;

namespace QinCanvasKit
{
    /// <summary>Rounded, tinted face drawn in the same canvas as the controls.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Enamel : MaskableGraphic
    {
        public Color Top;
        public Color Bottom;
        public float Radius;

        protected override void OnPopulateMesh(VertexHelper _mesh)
        {
            _mesh.Clear();
            Rect area = rectTransform.rect;
            float radius = Mathf.Min(Radius, Mathf.Min(area.height, area.width) * 0.5f);
            int slices = radius < 1f ? 1 : radius > 32 ? 20 : 7;
            _mesh.AddVert(area.center, Color.Lerp(Bottom, Top, 0.5f) * color, Vector2.one * .5f);
            for (int corner = 0; corner < 4; ++corner)
            {
                float x = corner == 0 || corner == 3 ? area.xMax - radius : area.xMin + radius;
                float y = corner < 2 ? area.yMax - radius : area.yMin + radius;
                for (int i = 0; i <= slices; ++i)
                {
                    float angle = (corner + i / (float)slices) * Mathf.PI * 0.5f;
                    Vector2 v = new Vector2(x + radius * Mathf.Cos(angle), y + radius * Mathf.Sin(angle));
                    Color tint = Color.Lerp(Bottom, Top, (v.y - area.yMin) / area.height) * color;
                    _mesh.AddVert(v, tint, Rect.PointToNormalized(area, v));
                    int end = _mesh.currentVertCount - 1;
                    if (end > 1) _mesh.AddTriangle(0, end, end - 1);
                }
            }
            _mesh.AddTriangle(0, 1, _mesh.currentVertCount - 1);
        }
    }
}
