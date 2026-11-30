using UnityEngine;
using UnityEngine.UI;

namespace DreamOfMilitary.Localization
{
    [AddComponentMenu("UI/Language Menu Glyph")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LanguageMenuGlyph : MaskableGraphic
    {
        public enum Shape { Globe, Check }
        [SerializeField] private Shape shape;
        public void SetShape(Shape value) { shape = value; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            var center = rect.center;
            var radius = Mathf.Min(rect.width, rect.height) * .43f;
            var thickness = Mathf.Max(1.5f, radius * .085f);
            if (shape == Shape.Check)
            {
                Line(mesh, center + new Vector2(-radius * .75f, 0f), center + new Vector2(-radius * .18f, -radius * .55f), thickness * 1.7f);
                Line(mesh, center + new Vector2(-radius * .18f, -radius * .55f), center + new Vector2(radius * .85f, radius * .65f), thickness * 1.7f);
                return;
            }
            Ellipse(mesh, center, radius, radius, thickness);
            Ellipse(mesh, center, radius * .46f, radius, thickness * .8f);
            Line(mesh, center + Vector2.left * radius, center + Vector2.right * radius, thickness * .8f);
            Latitude(mesh, center, radius, .48f, thickness * .8f);
            Latitude(mesh, center, radius, -.48f, thickness * .8f);
        }

        private void Latitude(VertexHelper mesh, Vector2 center, float radius, float latitude, float thickness)
        {
            var span = radius * Mathf.Sqrt(1f - latitude * latitude);
            var y = center.y + radius * latitude;
            var previous = new Vector2(center.x - span, y);
            for (var i = 1; i <= 20; i++)
            {
                var x = Mathf.Lerp(-span, span, i / 20f);
                var bend = radius * .10f * Mathf.Sign(latitude) * (1f - x * x / (span * span));
                var next = new Vector2(center.x + x, y - bend);
                Line(mesh, previous, next, thickness); previous = next;
            }
        }

        private void Ellipse(VertexHelper mesh, Vector2 center, float x, float y, float thickness)
        {
            var previous = center + new Vector2(x, 0f);
            for (var i = 1; i <= 64; i++)
            {
                var angle = i * Mathf.PI * 2f / 64f;
                var next = center + new Vector2(Mathf.Cos(angle) * x, Mathf.Sin(angle) * y);
                Line(mesh, previous, next, thickness); previous = next;
            }
        }

        private void Line(VertexHelper mesh, Vector2 from, Vector2 to, float thickness)
        {
            var direction = to - from;
            if (direction.sqrMagnitude < .0001f) return;
            var normal = new Vector2(-direction.y, direction.x).normalized * thickness * .5f;
            var index = mesh.currentVertCount;
            mesh.AddVert(from - normal, color, Vector2.zero);
            mesh.AddVert(from + normal, color, Vector2.zero);
            mesh.AddVert(to + normal, color, Vector2.zero);
            mesh.AddVert(to - normal, color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
