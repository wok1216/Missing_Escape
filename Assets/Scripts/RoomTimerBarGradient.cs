using UnityEngine;
using UnityEngine.UI;

// This effect is for the timer's untextured Image. Colors stay fixed to the
// full track as the remaining bar's left edge advances toward the right.
public sealed class RoomTimerBarGradient : BaseMeshEffect
{
    private Color middle;
    private Color end;
    private float startFraction;

    public void Configure(Color middleColor, Color endColor, float elapsedFraction)
    {
        float next = Mathf.Clamp01(elapsedFraction);
        if (middle == middleColor && end == endColor && startFraction == next) return;
        middle = middleColor;
        end = endColor;
        startFraction = next;
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;
        mesh.Clear();
        if (startFraction >= 1f) return;

        Rect rect = graphic.GetPixelAdjustedRect();
        if (startFraction < 0.5f) AddSegment(mesh, rect, startFraction, 0.5f);
        AddSegment(mesh, rect, Mathf.Max(startFraction, 0.5f), 1f);
    }

    private Color ColorAt(float fraction)
    {
        Color result = fraction <= 0.5f
            ? Color.Lerp(graphic.color, middle, fraction * 2f)
            : Color.Lerp(middle, end, (fraction - 0.5f) * 2f);
        // Opacity belongs to redBarColor, uniformly across the whole bar.
        result.a = graphic.color.a;
        return result;
    }

    private void AddSegment(VertexHelper mesh, Rect rect, float from, float to)
    {
        float left = Mathf.Lerp(rect.xMin, rect.xMax, (from - startFraction) / (1f - startFraction));
        float right = Mathf.Lerp(rect.xMin, rect.xMax, (to - startFraction) / (1f - startFraction));
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector3(left, rect.yMin), ColorAt(from), Vector2.zero);
        mesh.AddVert(new Vector3(left, rect.yMax), ColorAt(from), Vector2.up);
        mesh.AddVert(new Vector3(right, rect.yMax), ColorAt(to), Vector2.one);
        mesh.AddVert(new Vector3(right, rect.yMin), ColorAt(to), Vector2.right);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
