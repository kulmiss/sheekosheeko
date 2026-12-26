using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>
    /// Draws thick lines with round ends and soft edges, for letters and star pictures.
    /// Points are measured from the top left of the box, with y going down.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LineDrawing : Graphic
    {
        public sealed class Line
        {
            public readonly List<Vector2> Points = new List<Vector2>();
            public float Width;
        }

        const float Soft = 1.2f;
        const int RoundSteps = 18;

        public readonly List<Line> All = new List<Line>();

        public Line Add(float width)
        {
            var line = new Line { Width = width };
            All.Add(line);
            return line;
        }

        /// <summary>Call this after changing any points.</summary>
        public void Redraw() { SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var size = rectTransform.sizeDelta;
            var solid = (Color32)color;
            var clear = solid;
            clear.a = 0;
            foreach (var line in All)
            {
                var p = line.Points;
                if (p.Count == 0) continue;
                var r = line.Width / 2;
                Vector2 At(int i) => new Vector2(p[i].x - size.x / 2, size.y / 2 - p[i].y);
                Dot(vh, At(0), r, solid, clear);
                for (var i = 1; i < p.Count; i++)
                {
                    Vector2 a = At(i - 1), b = At(i), way = b - a;
                    var length = way.magnitude;
                    if (length > 0.01f) Bar(vh, a, b, new Vector2(-way.y / length, way.x / length), r, solid, clear);
                    // a dot at every joint keeps curves and corners round
                    Dot(vh, b, r, solid, clear);
                }
            }
        }

        static void Bar(VertexHelper vh, Vector2 a, Vector2 b, Vector2 side, float r, Color32 solid, Color32 clear)
        {
            var n = vh.currentVertCount;
            foreach (var end in new[] { a, b })
            {
                Vert(vh, end + side * (r + Soft), clear);
                Vert(vh, end + side * r, solid);
                Vert(vh, end - side * r, solid);
                Vert(vh, end - side * (r + Soft), clear);
            }
            for (var k = 0; k < 3; k++)
            {
                vh.AddTriangle(n + k, n + k + 1, n + k + 5);
                vh.AddTriangle(n + k, n + k + 5, n + k + 4);
            }
        }

        static void Dot(VertexHelper vh, Vector2 at, float r, Color32 solid, Color32 clear)
        {
            var n = vh.currentVertCount;
            Vert(vh, at, solid);
            for (var i = 0; i < RoundSteps; i++)
            {
                var a = i * 2 * Mathf.PI / RoundSteps;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vert(vh, at + way * r, solid);
                Vert(vh, at + way * (r + Soft), clear);
            }
            for (var i = 0; i < RoundSteps; i++)
            {
                int inner = n + 1 + i * 2, next = n + 1 + (i + 1) % RoundSteps * 2;
                vh.AddTriangle(n, inner, next);
                vh.AddTriangle(inner, inner + 1, next + 1);
                vh.AddTriangle(inner, next + 1, next);
            }
        }

        static void Vert(VertexHelper vh, Vector2 p, Color32 c) { vh.AddVert(new Vector3(p.x, p.y, 0), c, new Vector4(0, 0, 0, 0)); }
    }
}
