
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MetaballDemoController : MonoBehaviour
{
    [Header("等值面与网格参数")]

    [Range(0.01f, 2.0f)]
    public float isovalue = 0.3f;

    public float gridStep = 0.25f;

    public float boundMin = -10f;

    public float boundMax = 10f;

    [Header("更新频率")]
    public float stepInterval = 0.033f;

    private MetaballGrid grid;

    private Mesh mesh;

    private readonly List<Vector3> vertices =
        new List<Vector3>();

    private readonly List<int> triangles =
        new List<int>();

    private readonly List<Vector3> normals =
        new List<Vector3>();

    private float timer;

    void Awake()
    {
        mesh = new Mesh
        {
            name = "MetaballMesh",
            indexFormat = IndexFormat.UInt32
        };

        GetComponent<MeshFilter>().sharedMesh = mesh;

        grid = new MetaballGrid();

        grid.Init(
            gridStep,
            boundMin,
            boundMax
        );

        // 初始添加两个元球
        for (int i = 0; i < 2; i++)
        {
            grid.AddMetaball();
        }

        // 初始必须计算一次势场
        grid.UpdateScalarField();

        RebuildSurface();
    }

    void Update()
    {
        HandleInput();

        timer += Time.deltaTime;

        if (timer >= stepInterval)
        {
            timer -= stepInterval;

            grid.Step(stepInterval);

            RebuildSurface();
        }
    }

    // 键盘操作
    private void HandleInput()
    {
        bool isoChanged = false;

        // 降低等值面
        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            isovalue -= 0.02f;

            isovalue = Mathf.Max(0.01f, isovalue);

            isoChanged = true;
        }

        // 提高等值面
        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            isovalue += 0.02f;

            isovalue = Mathf.Min(2.0f, isovalue);

            isoChanged = true;
        }

        // 添加元球
        if (Input.GetKeyDown(KeyCode.Space))
        {
            grid.AddMetaball();

            grid.UpdateScalarField();

            isoChanged = true;
        }

        // 删除元球
        if (Input.GetKeyDown(KeyCode.Backspace) ||
            Input.GetKeyDown(KeyCode.Delete))
        {
            grid.RemoveMetaball();

            grid.UpdateScalarField();

            isoChanged = true;
        }

        if (isoChanged)
        {
            RebuildSurface();
        }
    }

    // 重新生成网格
    private void RebuildSurface()
    {
        grid.ConvertToPolygon(
            isovalue,
            vertices,
            triangles
        );

        mesh.Clear();

        if (vertices.Count == 0)
            return;

        // 设置顶点和三角形
        mesh.SetVertices(vertices);

        mesh.SetTriangles(triangles, 0);

        // 使用势场梯度计算平滑法线
        normals.Clear();

        for (int i = 0; i < vertices.Count; i++)
        {
            normals.Add(
                grid.CalculateNormal(vertices[i])
            );
        }

        mesh.SetNormals(normals);

        mesh.RecalculateBounds();
    }

    // 绘制计算区域边界
    void OnDrawGizmos()
    {
        Vector3 center = Vector3.one *
            ((boundMin + boundMax) * 0.5f);

        Vector3 size = Vector3.one *
            (boundMax - boundMin);

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireCube(center, size);
    }

    // 屏幕信息
    void OnGUI()
    {
        if (grid == null)
            return;

        GUI.Box(
            new Rect(10, 10, 290, 110),
            "Metaball System"
        );

        GUI.Label(
            new Rect(20, 35, 270, 20),
            $"Isovalue: {isovalue:F2} (Left/Right)"
        );

        GUI.Label(
            new Rect(20, 55, 270, 20),
            $"Metaball Count: {grid.metaballs.Count} (Space)"
        );

        GUI.Label(
            new Rect(20, 75, 270, 20),
            "Delete/Backspace: Remove Metaball"
        );

        GUI.Label(
            new Rect(20, 95, 270, 20),
            $"Triangles: {triangles.Count / 3}"
        );
    }

    void OnDestroy()
    {
        if (mesh != null)
        {
            Destroy(mesh);
        }
    }
}
