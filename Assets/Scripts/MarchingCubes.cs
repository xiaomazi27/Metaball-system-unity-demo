
using System.Collections.Generic;
using UnityEngine;

public static class MarchingCubes
{
    // 立方体的8个顶点
    private static readonly Vector3[] CornerOffsets =
    {
        new Vector3(0, 0, 0),
        new Vector3(1, 0, 0),
        new Vector3(1, 0, 1),
        new Vector3(0, 0, 1),
        new Vector3(0, 1, 0),
        new Vector3(1, 1, 0),
        new Vector3(1, 1, 1),
        new Vector3(0, 1, 1)
    };

    // 将立方体分成6个四面体
    private static readonly int[,] Tetrahedrons =
    {
        { 0, 5, 1, 6 },
        { 0, 1, 2, 6 },
        { 0, 2, 3, 6 },
        { 0, 3, 7, 6 },
        { 0, 7, 4, 6 },
        { 0, 4, 5, 6 }
    };

    // 等值面边缘插值
    private static Vector3 VertexInterp(
        float isoLevel,
        Vector3 p1,
        Vector3 p2,
        float val1,
        float val2)
    {
        float diff = val2 - val1;

        if (Mathf.Abs(diff) < 0.000001f)
            return (p1 + p2) * 0.5f;

        float t = Mathf.Clamp01((isoLevel - val1) / diff);

        return Vector3.Lerp(p1, p2, t);
    }

    // 确保三角形法线朝向低势场区域
    private static void AddTriangle(
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 outward,
        List<Vector3> vertices,
        List<int> triangles)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a);

        if (Vector3.Dot(normal, outward) < 0f)
        {
            Vector3 temp = b;
            b = c;
            c = temp;
        }

        int index = vertices.Count;

        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);

        triangles.Add(index);
        triangles.Add(index + 1);
        triangles.Add(index + 2);
    }

    // 对单个四面体进行等值面提取
    private static void PolygoniseTetrahedron(
        Vector3[] positions,
        float[] values,
        float isoLevel,
        List<Vector3> vertices,
        List<int> triangles)
    {
        List<int> inside = new List<int>();
        List<int> outside = new List<int>();

        for (int i = 0; i < 4; i++)
        {
            if (values[i] >= isoLevel)
                inside.Add(i);
            else
                outside.Add(i);
        }

        // 没有等值面穿过
        if (inside.Count == 0 || inside.Count == 4)
            return;

        Vector3 insideCenter = Vector3.zero;
        Vector3 outsideCenter = Vector3.zero;

        foreach (int i in inside)
            insideCenter += positions[i];

        foreach (int i in outside)
            outsideCenter += positions[i];

        insideCenter /= inside.Count;
        outsideCenter /= outside.Count;

        Vector3 outward = outsideCenter - insideCenter;

        // 一个顶点在内部，三个在外部
        if (inside.Count == 1)
        {
            Vector3 a = VertexInterp(
                isoLevel,
                positions[inside[0]],
                positions[outside[0]],
                values[inside[0]],
                values[outside[0]]);

            Vector3 b = VertexInterp(
                isoLevel,
                positions[inside[0]],
                positions[outside[1]],
                values[inside[0]],
                values[outside[1]]);

            Vector3 c = VertexInterp(
                isoLevel,
                positions[inside[0]],
                positions[outside[2]],
                values[inside[0]],
                values[outside[2]]);

            AddTriangle(a, b, c, outward, vertices, triangles);
        }

        // 三个顶点在内部，一个在外部
        else if (inside.Count == 3)
        {
            Vector3 a = VertexInterp(
                isoLevel,
                positions[outside[0]],
                positions[inside[0]],
                values[outside[0]],
                values[inside[0]]);

            Vector3 b = VertexInterp(
                isoLevel,
                positions[outside[0]],
                positions[inside[1]],
                values[outside[0]],
                values[inside[1]]);

            Vector3 c = VertexInterp(
                isoLevel,
                positions[outside[0]],
                positions[inside[2]],
                values[outside[0]],
                values[inside[2]]);

            AddTriangle(a, b, c, outward, vertices, triangles);
        }

        // 两个顶点在内部，两个在外部
        else if (inside.Count == 2)
        {
            Vector3 a = VertexInterp(
                isoLevel,
                positions[inside[0]],
                positions[outside[0]],
                values[inside[0]],
                values[outside[0]]);

            Vector3 b = VertexInterp(
                isoLevel,
                positions[inside[0]],
                positions[outside[1]],
                values[inside[0]],
                values[outside[1]]);

            Vector3 c = VertexInterp(
                isoLevel,
                positions[inside[1]],
                positions[outside[0]],
                values[inside[1]],
                values[outside[0]]);

            Vector3 d = VertexInterp(
                isoLevel,
                positions[inside[1]],
                positions[outside[1]],
                values[inside[1]],
                values[outside[1]]);

            // 四边形拆成两个三角形
            AddTriangle(a, b, c, outward, vertices, triangles);
            AddTriangle(c, b, d, outward, vertices, triangles);
        }
    }

    // 对一个立方体进行等值面提取
    public static void PolygoniseCell(
        Vector3 cellOrigin,
        float cellSize,
        float[] cornerValues,
        float isoLevel,
        List<Vector3> outVertices,
        List<int> outTriangles)
    {
        if (cornerValues == null || cornerValues.Length < 8)
            return;

        if (isoLevel <= 0f)
            return;

        Vector3[] corners = new Vector3[8];

        for (int i = 0; i < 8; i++)
        {
            corners[i] =
                cellOrigin + CornerOffsets[i] * cellSize;
        }

        // 分别处理6个四面体
        for (int t = 0; t < 6; t++)
        {
            Vector3[] tetraPositions = new Vector3[4];
            float[] tetraValues = new float[4];

            for (int i = 0; i < 4; i++)
            {
                int cornerIndex = Tetrahedrons[t, i];

                tetraPositions[i] = corners[cornerIndex];
                tetraValues[i] = cornerValues[cornerIndex];
            }

            PolygoniseTetrahedron(
                tetraPositions,
                tetraValues,
                isoLevel,
                outVertices,
                outTriangles
            );
        }
    }
}
