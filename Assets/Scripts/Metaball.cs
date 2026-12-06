using UnityEngine;

public class Metaball
{
    public Vector3 position;
    public Vector3 velocity;

    public float radius;
    public float strength;

    public Metaball(
        Vector3 pos,
        Vector3 vel,
        float rad = 2.5f,
        float str = 1.0f)
    {
        position = pos;
        velocity = vel;
        radius = rad;
        strength = str;
    }

    // 势场函数
    public float Evaluate(Vector3 samplePos)
    {
        float sqrDist =
            (samplePos - position).sqrMagnitude;

        float sqrRadius = radius * radius;

        if (sqrDist >= sqrRadius)
            return 0f;

        float t = 1f - sqrDist / sqrRadius;

        return strength * t * t * t;
    }

    // 更新元球位置及边界反弹
    public void Step(
        float deltaTime,
        float boundMin,
        float boundMax)
    {
        position += velocity * deltaTime;

        // 保证元球整体尽量处于计算区域内部
        float margin = radius + 0.5f;

        float minB = boundMin + margin;
        float maxB = boundMax - margin;

        if (minB > maxB)
        {
            minB = boundMin;
            maxB = boundMax;
        }

        // X轴
        if (position.x < minB)
        {
            position.x = minB;
            velocity.x = Mathf.Abs(velocity.x);
        }
        else if (position.x > maxB)
        {
            position.x = maxB;
            velocity.x = -Mathf.Abs(velocity.x);
        }

        // Y轴
        if (position.y < minB)
        {
            position.y = minB;
            velocity.y = Mathf.Abs(velocity.y);
        }
        else if (position.y > maxB)
        {
            position.y = maxB;
            velocity.y = -Mathf.Abs(velocity.y);
        }

        // Z轴
        if (position.z < minB)
        {
            position.z = minB;
            velocity.z = Mathf.Abs(velocity.z);
        }
        else if (position.z > maxB)
        {
            position.z = maxB;
            velocity.z = -Mathf.Abs(velocity.z);
        }
    }
}
