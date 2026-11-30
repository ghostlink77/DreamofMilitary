using UnityEngine;
using UnityEngine.UI;

/// <summary>A sharp comic frame drawn as UI geometry, without a texture.</summary>
[AddComponentMenu("UI/Angular Speech Bubble")]
[DisallowMultipleComponent]
public sealed class AngularSpeechBubble : MaskableGraphic
{
    // Clockwise, with a left-pointing tail. The body centre sees every edge,
    // so this concave outline can be filled with a triangle fan.
    private static readonly Vector2[] Outline =
    {
        new(0.15f, 0.90f),
        new(0.995f, 0.99f),
        new(0.94f, 0.08f),
        new(0.15f, 0.16f),
        new(0.17f, 0.40f),
        new(0.00f, 0.48f),
        new(0.15f, 0.62f)
    };

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        if (rect.width <= 0f || rect.height <= 0f)
        {
            return;
        }

        var shadow = rect;
        shadow.position += new Vector2(5f, -6f);
        DrawShape(mesh, shadow, Color.black);
        DrawShape(mesh, rect, Color.black);
        DrawShape(mesh, Inset(rect, 3f), Color.white);
        DrawShape(mesh, Inset(rect, 9f), new Color(0.055f, 0.055f, 0.055f));
    }

    private void DrawShape(VertexHelper mesh, Rect rect, Color shade)
    {
        var first = mesh.currentVertCount;
        var tint = shade * color;
        mesh.AddVert(new Vector3(rect.xMin + rect.width * 0.56f,
            rect.yMin + rect.height * 0.52f), tint, Vector2.zero);
        foreach (var point in Outline)
        {
            mesh.AddVert(new Vector3(rect.xMin + rect.width * point.x,
                rect.yMin + rect.height * point.y), tint, Vector2.zero);
        }

        for (var index = 0; index < Outline.Length; index++)
        {
            mesh.AddTriangle(first, first + index + 1, first + (index + 1) % Outline.Length + 1);
        }
    }

    private static Rect Inset(Rect rect, float amount)
    {
        amount = Mathf.Min(amount, Mathf.Min(rect.width, rect.height) * 0.1f);
        return new Rect(rect.xMin + amount, rect.yMin + amount,
            rect.width - amount * 2f, rect.height - amount * 2f);
    }
}
