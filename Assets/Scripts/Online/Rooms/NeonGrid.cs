using UnityEngine;
using UnityEngine.UI;

/// <summary>Arcade floor of the approved Ready menu mockup: lines that open towards the player. Decoration only.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class NeonGrid : MaskableGraphic
{
    const int Columns = 14;
    const int Rows = 9;
    const float LineWidth = 3f;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        for (int i = 0; i <= Columns; i++)
        {
            float t = i / (float)Columns - 0.5f;
            // Bottom is 3x wider than the horizon: that is what reads as perspective.
            AddLine(mesh, new Vector2(r.center.x + t * r.width, r.yMax), new Vector2(r.center.x + t * r.width * 3f, r.yMin), Vector2.right);
        }
        for (int i = 0; i <= Rows; i++)
        {
            float depth = i / (float)Rows;
            float y = Mathf.Lerp(r.yMax, r.yMin, depth * depth);
            AddLine(mesh, new Vector2(r.xMin, y), new Vector2(r.xMax, y), Vector2.up);
        }
    }

    void AddLine(VertexHelper mesh, Vector2 from, Vector2 to, Vector2 thickness)
    {
        Vector2 half = thickness * (LineWidth * 0.5f);
        int first = mesh.currentVertCount;
        mesh.AddVert(from - half, color, Vector2.zero);
        mesh.AddVert(from + half, color, Vector2.zero);
        mesh.AddVert(to + half, color, Vector2.zero);
        mesh.AddVert(to - half, color, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
