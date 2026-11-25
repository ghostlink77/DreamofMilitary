using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
[DisallowMultipleComponent]
public sealed class SettingsPanelGraphic : MaskableGraphic
{
    private static readonly Vector2[] Corners =
    {
        new(.04f, 1f), new(.96f, 1f), new(1f, .78f), new(1f, .22f),
        new(.96f, 0f), new(.04f, 0f), new(0f, .22f), new(0f, .78f)
    };

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        Draw(mesh, rect, 0f, Color.black);
        Draw(mesh, rect, 2f, Color.white);
        Draw(mesh, rect, 5f, Color.black);
        Draw(mesh, rect, 7f, Color.white);
    }

    private void Draw(VertexHelper mesh, Rect rect, float inset, Color shade)
    {
        var size = rect.size - Vector2.one * inset * 2f;
        if (size.x <= 0f || size.y <= 0f) return;
        var tint = shade * color;
        var start = mesh.currentVertCount;
        mesh.AddVert(rect.center, tint, Vector2.zero);
        foreach (var corner in Corners)
            mesh.AddVert(rect.min + Vector2.one * inset + Vector2.Scale(corner, size), tint, Vector2.zero);
        for (var i = 0; i < Corners.Length; i++)
            mesh.AddTriangle(start, start + i + 1, start + (i + 1) % Corners.Length + 1);
    }
}
