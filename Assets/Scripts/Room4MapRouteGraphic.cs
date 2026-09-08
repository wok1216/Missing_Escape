using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Free-form player notes, not a route answer checker. Coordinates match the 1536x1024 map.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class Room4MapRouteGraphic : MaskableGraphic
{
    private readonly List<Vector2> points = new List<Vector2>();
    public int PointCount => points.Count;
    public Vector2[] CapturePoints() => points.ToArray();

    public void Append(Vector2 point)
    {
        if (points.Count > 0 && points[points.Count - 1] == point) return;
        points.Add(point);
        SetVerticesDirty();
    }

    public void ClearRoute()
    {
        points.Clear();
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds = rectTransform.rect;
        float radius = 3f * bounds.width / 1536f;
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 end = Local(points[i], bounds);
            // A small marker also makes the first selected building visible.
            Quad(mesh, end + new Vector2(-radius, -radius), end + new Vector2(-radius, radius),
                end + new Vector2(radius, radius), end + new Vector2(radius, -radius));
            if (i == 0) continue;
            Vector2 start = Local(points[i - 1], bounds);
            Vector2 delta = end - start;
            Vector2 normal = new Vector2(-delta.y, delta.x).normalized * radius;
            Quad(mesh, start - normal, start + normal, end + normal, end - normal);
        }
    }

    private static Vector2 Local(Vector2 pixel, Rect bounds) =>
        new Vector2(bounds.xMin + pixel.x / 1536f * bounds.width,
            bounds.yMax - pixel.y / 1024f * bounds.height);

    private void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector2.zero);
        mesh.AddVert(b, color, Vector2.zero);
        mesh.AddVert(c, color, Vector2.zero);
        mesh.AddVert(d, color, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
