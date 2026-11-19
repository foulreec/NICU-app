using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    // Lightweight, scalable map art; world buttons provide the readable interactive labels.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class JourneyMapGraphic : MaskableGraphic
    {
        [SerializeField] private int currentWorld;
        [SerializeField] private int completedWorlds;
        public void SetProgress(int world, int completed)
        {
            currentWorld = world; completedWorlds = completed; SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            var ink = ForestTheme.Accent;
            var gold = ForestTheme.Gold;
            Vector2 Point(int i) => new Vector2(rect.xMin + 26 + (rect.width - 52) * i / 5f,
                rect.center.y + (i % 2 == 0 ? -12 : 12));
            for (int i = 0; i < 5; i++) Line(mesh, Point(i), Point(i + 1), 4, ForestTheme.Selected);
            for (int i = 0; i < 6; i++)
            {
                Circle(mesh, Point(i), 10, (completedWorlds & (1 << i)) != 0 ? gold : ForestTheme.Muted);
                Circle(mesh, Point(i), 4, ForestTheme.Background);
            }
            // A small traveler carries the lantern above their current waypoint.
            Vector2 traveler = Point(currentWorld) + Vector2.up * 30;
            Circle(mesh, traveler + Vector2.up * 10, 7, ink);
            Triangle(mesh, traveler + new Vector2(0, 4), traveler + new Vector2(-10, -12), traveler + new Vector2(10, -12), ink);
            Circle(mesh, traveler + new Vector2(15, -4), 8, ForestTheme.Accent);
            Circle(mesh, traveler + new Vector2(15, -4), 4, gold);
            Vector2 home = Point(5) + Vector2.down * 36;
            Triangle(mesh, home + new Vector2(-12, 4), home + new Vector2(0, 15), home + new Vector2(12, 4), ink);
            Quad(mesh, home + new Vector2(-9, -10), home + new Vector2(9, 4), ink);
            Quad(mesh, home + new Vector2(-3, -10), home + new Vector2(3, -1), gold);
        }

        private static void Circle(VertexHelper mesh, Vector2 center, float radius, Color tint)
        {
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12;
                Triangle(mesh, center, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius,
                    center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, tint);
            }
        }

        private static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color tint)
        {
            Vector2 normal = new Vector2(-(to - from).y, (to - from).x).normalized * width / 2;
            Triangle(mesh, from - normal, from + normal, to + normal, tint);
            Triangle(mesh, from - normal, to + normal, to - normal, tint);
        }

        private static void Quad(VertexHelper mesh, Vector2 min, Vector2 max, Color tint)
        {
            Triangle(mesh, min, new Vector2(min.x, max.y), max, tint);
            Triangle(mesh, min, max, new Vector2(max.x, min.y), tint);
        }

        private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero); mesh.AddVert(b, tint, Vector2.zero); mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
        }
    }
}
