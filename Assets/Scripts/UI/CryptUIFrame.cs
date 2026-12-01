using UnityEngine;
using UnityEngine.UI;

namespace EcosDeLaCripta.UI
{
    /// <summary>Marco octogonal de doble borde para paneles y controles de la cripta.</summary>
    public sealed class CryptUIFrame : MaskableGraphic
    {
        [SerializeField, Range(1f, 12f)] private float thickness = 3f;
        [SerializeField, Range(2f, 40f)] private float cornerCut = 18f;

        public void Configure(float borderThickness, float clippedCorner)
        {
            thickness = borderThickness;
            cornerCut = clippedCorner;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float inset = thickness;
            float cut = Mathf.Min(cornerCut, Mathf.Min(rect.width, rect.height) * 0.2f);
            Vector2[] outer = Octagon(rect, cut);
            Rect innerRect = new Rect(rect.xMin + inset, rect.yMin + inset, rect.width - inset * 2f, rect.height - inset * 2f);
            Vector2[] inner = Octagon(innerRect, Mathf.Max(1f, cut - inset));
            Color32 tint = color;
            for (int i = 0; i < 8; i++)
            {
                int next = (i + 1) % 8;
                int start = vh.currentVertCount;
                AddVertex(vh, outer[i], tint); AddVertex(vh, outer[next], tint);
                AddVertex(vh, inner[next], tint); AddVertex(vh, inner[i], tint);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
        }

        private static Vector2[] Octagon(Rect r, float c) => new[]
        {
            new Vector2(r.xMin + c, r.yMin), new Vector2(r.xMax - c, r.yMin),
            new Vector2(r.xMax, r.yMin + c), new Vector2(r.xMax, r.yMax - c),
            new Vector2(r.xMax - c, r.yMax), new Vector2(r.xMin + c, r.yMax),
            new Vector2(r.xMin, r.yMax - c), new Vector2(r.xMin, r.yMin + c)
        };

        private static void AddVertex(VertexHelper vh, Vector2 point, Color32 tint)
        {
            vh.AddVert(point, tint, Vector2.zero);
        }
    }
}
