using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Editor-only VISUAL guide for a finite region of a Tilemap.
/// Does not set Tilemap bounds, read/write tiles, change colliders, or change rendering.
/// Attach to the Ground GameObject that already has a Tilemap component.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Tilemap))]
public sealed class ZimboTilemapGridGuide : MonoBehaviour
{
    [Header("Visible grid size (cells)")]
    [Min(1)] public int columns = 32;
    [Min(1)] public int rows = 32;

    [Header("First cell (Tilemap cell coordinates)")]
    public Vector2Int startCell = Vector2Int.zero;

    [Header("Appearance - Scene view only")]
    public bool showGrid = true;
    public Color lineColor = new Color(0.18f, 0.9f, 0.88f, 0.58f);
    public Color outlineColor = new Color(1f, 0.72f, 0.25f, 0.95f);
    [Min(0f)] public float surfaceOffset = 0.02f;

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!showGrid) return;

        Tilemap map = GetComponent<Tilemap>();
        if (map == null) return;

        DrawGrid(map, Gizmos.DrawLine);
    }

    // Keep grid geometry independently testable; Gizmos.DrawLine itself can
    // only run inside Unity's OnDrawGizmos callback.
    private void DrawGrid(Tilemap map, System.Action<Vector3, Vector3> drawLine)
    {
        if (map == null || drawLine == null) return;

        // Draw using actual Tilemap cell-to-world conversion. This follows XY
        // and XZ setups (including Grid Cell Swizzle = XZY), positions and scales.
        int w = Mathf.Clamp(columns, 1, 512);
        int h = Mathf.Clamp(rows, 1, 512);
        int sx = startCell.x;
        int sy = startCell.y;

        Vector3 origin = map.CellToWorld(new Vector3Int(sx, sy, 0));
        Vector3 stepX = map.CellToWorld(new Vector3Int(sx + 1, sy, 0)) - origin;
        Vector3 stepY = map.CellToWorld(new Vector3Int(sx, sy + 1, 0)) - origin;
        if (stepX.sqrMagnitude < 0.0000001f || stepY.sqrMagnitude < 0.0000001f) return;

        Vector3 normal = Vector3.Cross(stepX, stepY).normalized;
        // For XZ, keep the guide just above the ground. For XY, nudge toward
        // the usual 2D Scene view camera (negative Z).
        if (Mathf.Abs(normal.y) > Mathf.Abs(normal.z))
        {
            if (normal.y < 0f) normal = -normal;
        }
        else if (normal.z > 0f)
        {
            normal = -normal;
        }
        Vector3 offset = normal * surfaceOffset;
        Vector3 a = origin + offset;

        Color previous = Gizmos.color;
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.identity;

        Gizmos.color = lineColor;
        for (int x = 1; x < w; x++)
            drawLine(a + stepX * x, a + stepX * x + stepY * h);
        for (int y = 1; y < h; y++)
            drawLine(a + stepY * y, a + stepY * y + stepX * w);

        Gizmos.color = outlineColor;
        Vector3 b = a + stepX * w;
        Vector3 c = b + stepY * h;
        Vector3 d = a + stepY * h;
        drawLine(a, b);
        drawLine(b, c);
        drawLine(c, d);
        drawLine(d, a);

        Gizmos.color = previous;
        Gizmos.matrix = previousMatrix;
    }

    private void OnValidate()
    {
        columns = Mathf.Clamp(columns, 1, 512);
        rows = Mathf.Clamp(rows, 1, 512);
        surfaceOffset = Mathf.Max(0f, surfaceOffset);
        UnityEditor.SceneView.RepaintAll();
    }
#endif
}
