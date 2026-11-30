using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
[DisallowMultipleComponent]
public sealed class HelpIconFrame : MaskableGraphic
{
    private static readonly Vector2[] Corners =
    {
        new(.18f, 1), new(.82f, 1), new(1, .82f), new(1, .18f),
        new(.82f, 0), new(.18f, 0), new(0, .18f), new(0, .82f)
    };
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        Draw(mesh, rect, 0, Color.black);
        Draw(mesh, rect, 2, Color.white);
        Draw(mesh, rect, 4, Color.black);
        Draw(mesh, rect, 6, Color.gray);
        Draw(mesh, rect, 9, new Color(.08f, .08f, .08f));
    }
    private void Draw(VertexHelper mesh, Rect rect, float inset, Color shade)
    {
        var start = mesh.currentVertCount;
        var tint = shade * color;
        var size = rect.size - Vector2.one * inset * 2;
        mesh.AddVert(rect.center, tint, Vector2.zero);
        foreach (var p in Corners)
            mesh.AddVert(rect.min + Vector2.one * inset + Vector2.Scale(p, size), tint, Vector2.zero);
        for (var i = 0; i < Corners.Length; i++)
            mesh.AddTriangle(start, start + i + 1, start + (i + 1) % Corners.Length + 1);
    }
}
