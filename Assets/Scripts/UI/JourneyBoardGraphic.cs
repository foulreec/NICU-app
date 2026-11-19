using JourneyHome.Data;
using UnityEngine;
using UnityEngine.UI;

namespace JourneyHome.UI
{
    // Resolution-independent board art: stepping stones, bridges, winding vines, and a lantern.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class JourneyBoardGraphic : MaskableGraphic
    {
        private float position;
        private bool transitioning;
        private int transitionFrom, transitionTo;
        private float transitionTime;
        public void SetPosition(float value) { position = value; transitioning = false; SetVerticesDirty(); }
        public void SetTransition(int from, int to, float t)
        { transitioning = true; transitionFrom = from; transitionTo = to; transitionTime = Mathf.Clamp01(t); SetVerticesDirty(); }
        public static Vector2 Center(int space)
        {
            int row = space / 5, col = row % 2 == 0 ? space % 5 : 4 - space % 5;
            return new Vector2((col + 0.5f) / 5, (row + 0.5f) / 6);
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            Vector2 Point(int i) { var p = Center(i); return new Vector2(rect.xMin + p.x * rect.width, rect.yMin + p.y * rect.height); }
            float tile = Mathf.Min(rect.width / 5, rect.height / 6);
            for (int i = 0; i < 30; i++)
            {
                var center = Point(i);
                var shade = Color.Lerp(ForestTheme.Surface, ForestTheme.Selected, (i / 5) * 0.09f);
                Box(mesh, center - new Vector2(rect.width / 10 - 3, rect.height / 12 - 3),
                    center + new Vector2(rect.width / 10 - 3, rect.height / 12 - 3), shade);
                if (i < 29) Line(mesh, center, Point(i + 1), 2, new Color(0.65f, 0.78f, 0.64f, 0.24f));
                // Small leaf clusters make the empty corners feel like a forest floor.
                var leaf = center + new Vector2(-tile * 0.28f, -tile * 0.26f);
                Disc(mesh, leaf, tile * 0.045f, ForestTheme.Selected);
                Disc(mesh, leaf + new Vector2(4, 3), tile * 0.035f, ForestTheme.Accent);
            }
            for (int i = 0; i < 3; i++)
            {
                Vector2 a = Point(JourneyBoardRules.BridgeStarts[i]), b = Point(JourneyBoardRules.BridgeEnds[i]);
                Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized * 5;
                Line(mesh, a - normal, b - normal, 2.5f, ForestTheme.Gold);
                Line(mesh, a + normal, b + normal, 2.5f, ForestTheme.Gold);
                for (int rung = 1; rung < 8; rung++)
                { var p = Vector2.Lerp(a, b, rung / 8f); Line(mesh, p - normal, p + normal, 2, ForestTheme.Gold); }
                a = Point(JourneyBoardRules.TrailStarts[i]); b = Point(JourneyBoardRules.TrailEnds[i]);
                normal = new Vector2(-(b - a).y, (b - a).x).normalized;
                var previous = a;
                var vine = new Color32(191, 155, 176, 255);
                for (int segment = 1; segment <= 24; segment++)
                {
                    float t = segment / 24f;
                    var p = Vector2.Lerp(a, b, t) + normal * Mathf.Sin(t * Mathf.PI * 4) * tile * 0.1f;
                    Line(mesh, previous, p, 4, vine); previous = p;
                }
                Disc(mesh, b, 4, vine);
            }
            int low = Mathf.Clamp(Mathf.FloorToInt(position), 0, 29), high = Mathf.Min(29, low + 1);
            Vector2 traveler = Vector2.Lerp(Point(low), Point(high), position - low);
            if (transitioning) traveler = Vector2.Lerp(Point(transitionFrom), Point(transitionTo), transitionTime);
            Disc(mesh, traveler, tile * 0.31f, new Color(0.83f, 0.72f, 0.48f, 0.13f));
            Disc(mesh, traveler, tile * 0.23f, ForestTheme.Gold);
            Disc(mesh, traveler, tile * 0.18f, ForestTheme.Background);
            Box(mesh, traveler + new Vector2(-5, -6), traveler + new Vector2(5, 5), ForestTheme.Gold);
            Line(mesh, traveler + new Vector2(-4, 7), traveler + new Vector2(0, 11), 2, ForestTheme.Accent);
            Line(mesh, traveler + new Vector2(0, 11), traveler + new Vector2(4, 7), 2, ForestTheme.Accent);
        }
        private static void Box(VertexHelper mesh, Vector2 a, Vector2 b, Color color)
        { Triangle(mesh, a, new Vector2(a.x, b.y), b, color); Triangle(mesh, a, b, new Vector2(b.x, a.y), color); }
        private static void Disc(VertexHelper mesh, Vector2 p, float radius, Color color)
        {
            for (int i = 0; i < 20; i++) Triangle(mesh, p,
                p + new Vector2(Mathf.Cos(i * Mathf.PI / 10), Mathf.Sin(i * Mathf.PI / 10)) * radius,
                p + new Vector2(Mathf.Cos((i + 1) * Mathf.PI / 10), Mathf.Sin((i + 1) * Mathf.PI / 10)) * radius, color);
        }
        private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color color)
        {
            var n = new Vector2(-(b - a).y, (b - a).x).normalized * width / 2;
            Triangle(mesh, a - n, a + n, b + n, color); Triangle(mesh, a - n, b + n, b - n, color);
        }
        private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero); mesh.AddVert(b, color, Vector2.zero); mesh.AddVert(c, color, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
        }
    }
}
