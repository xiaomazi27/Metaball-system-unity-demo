
using System.Collections.Generic;
using UnityEngine;

public class MetaballGrid
{
    public float stepSize;
    public float minBound;
    public float maxBound;
    public int pointsPerAxis;

    private float[,,] scalarField;

    public readonly List<Metaball> metaballs =
        new List<Metaball>();

    public void Init(float step, float minVal, float maxVal)
    {
        stepSize = step;
        minBound = minVal;
        maxBound = maxVal;

        pointsPerAxis = Mathf.Max(
            2,
            Mathf.FloorToInt(
                (maxBound - minBound) / stepSize
            ) + 1
        );

        scalarField = new float[
            pointsPerAxis,
            pointsPerAxis,
            pointsPerAxis
        ];

        metaballs.Clear();
    }

    // 添加元球
    public void AddMetaball()
    {
        float radius = 3.2f;

        // 限制随机位置，避免元球超出计算区域
        float margin = radius + stepSize;

        float minPos = minBound + margin;
        float maxPos = maxBound - margin;

        if (minPos > maxPos)
        {
            minPos = minBound;
            maxPos = maxBound;
        }

        Vector3 randomPos = new Vector3(
            Random.Range(minPos, maxPos),
            Random.Range(minPos, maxPos),
            Random.Range(minPos, maxPos)
        );

        // 提高元球移动速度
        Vector3 randomVel = new Vector3(
            Random.Range(-6f, 6f),
            Random.Range(-6f, 6f),
            Random.Range(-6f, 6f)
        );

        // 避免速度过小
        if (randomVel.sqrMagnitude < 4f)
        {
            randomVel = Random.onUnitSphere * 6f;
        }

        metaballs.Add(
            new Metaball(
                randomPos,
                randomVel,
                radius,
                1.0f
            )
        );
    }

    // 删除最后一个元球
    public void RemoveMetaball()
    {
        if (metaballs.Count > 0)
        {
            metaballs.RemoveAt(metaballs.Count - 1);
        }
    }

    // 更新元球
    public void Step(float deltaTime)
    {
        foreach (Metaball ball in metaballs)
        {
            ball.Step(
                deltaTime,
                minBound,
                maxBound
            );
        }

        UpdateScalarField();
    }

    // 计算整个势场
    public void UpdateScalarField()
    {
        for (int x = 0; x < pointsPerAxis; x++)
        {
            float px = minBound + x * stepSize;

            for (int y = 0; y < pointsPerAxis; y++)
            {
                float py = minBound + y * stepSize;

                for (int z = 0; z < pointsPerAxis; z++)
                {
                    float pz = minBound + z * stepSize;

                    Vector3 samplePos =
                        new Vector3(px, py, pz);

                    float sum = 0f;

                    for (int i = 0; i < metaballs.Count; i++)
                    {
                        sum += metaballs[i].Evaluate(samplePos);
                    }

                    scalarField[x, y, z] = sum;
                }
            }
        }
    }

    // 直接计算指定位置的势场值
    private float EvaluateField(Vector3 pos)
    {
        float sum = 0f;

        for (int i = 0; i < metaballs.Count; i++)
        {
            sum += metaballs[i].Evaluate(pos);
        }

        return sum;
    }

    // 根据势场梯度计算平滑法线
    public Vector3 CalculateNormal(Vector3 pos)
    {
        float h = Mathf.Max(0.01f, stepSize * 0.1f);

        float dx =
            EvaluateField(pos + Vector3.right * h) -
            EvaluateField(pos - Vector3.right * h);

        float dy =
            EvaluateField(pos + Vector3.up * h) -
            EvaluateField(pos - Vector3.up * h);

        float dz =
            EvaluateField(pos + Vector3.forward * h) -
            EvaluateField(pos - Vector3.forward * h);

        Vector3 gradient = new Vector3(dx, dy, dz);

        // 势场由内向外递减，因此取负梯度
        if (gradient.sqrMagnitude < 0.0000001f)
            return Vector3.up;

        return -gradient.normalized;
    }

    // 提取等值面
    public void ConvertToPolygon(
        float isoValue,
        List<Vector3> vertices,
        List<int> triangles)
    {
        vertices.Clear();
        triangles.Clear();

        if (scalarField == null || isoValue <= 0f)
            return;

        float[] cellValues = new float[8];

        int cells = pointsPerAxis - 1;

        for (int x = 0; x < cells; x++)
        {
            float px = minBound + x * stepSize;

            for (int y = 0; y < cells; y++)
            {
                float py = minBound + y * stepSize;

                for (int z = 0; z < cells; z++)
                {
                    float pz = minBound + z * stepSize;

                    cellValues[0] = scalarField[x, y, z];
                    cellValues[1] = scalarField[x + 1, y, z];
                    cellValues[2] = scalarField[x + 1, y, z + 1];
                    cellValues[3] = scalarField[x, y, z + 1];

                    cellValues[4] = scalarField[x, y + 1, z];
                    cellValues[5] = scalarField[x + 1, y + 1, z];
                    cellValues[6] = scalarField[x + 1, y + 1, z + 1];
                    cellValues[7] = scalarField[x, y + 1, z + 1];

                    MarchingCubes.PolygoniseCell(
                        new Vector3(px, py, pz),
                        stepSize,
                        cellValues,
                        isoValue,
                        vertices,
                        triangles
                    );
                }
            }
        }
    }
}
