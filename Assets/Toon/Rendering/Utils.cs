using UnityEngine;

public static class Utils
{
    public static Bounds TransformBounds(this Bounds localBounds, Matrix4x4 localToWorld)
    {
        Vector3 center = localToWorld.MultiplyPoint3x4(localBounds.center);

        Vector3 right = localToWorld.MultiplyVector(Vector3.right);
        Vector3 up = localToWorld.MultiplyVector(Vector3.up);
        Vector3 fwd = localToWorld.MultiplyVector(Vector3.forward);

        Vector3 ext = localBounds.extents;

        // 每个方向先乘，再取绝对值
        Vector3 worldExtents =
            Abs(ext.x * right) +
            Abs(ext.y * up) +
            Abs(ext.z * fwd);

        return new Bounds(center, 2.0f * worldExtents);
    }

    private static Vector3 Abs(Vector3 v)
    {
        return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}