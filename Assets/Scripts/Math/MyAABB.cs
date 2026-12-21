[System.Serializable]
public struct MyAABB {

    public MyVector3 min;
    public MyVector3 max;

    public MyAABB(MyVector3 min, MyVector3 max) {
        this.min = min;
        this.max = max;
    }

    public static MyAABB FromCenterSize(MyVector3 center, MyVector3 size) {
        MyVector3 half = size * 0.5f;
        return new MyAABB(center - half, center + half);
    }

    public MyVector3 ClosestPoint(MyVector3 p) {
        return new MyVector3(
            MyMath.Clamp(p.x, min.x, max.x),
            MyMath.Clamp(p.y, min.y, max.y),
            MyMath.Clamp(p.z, min.z, max.z)
            );
    }

    // Slab method: distance along the ray to the point where it enters the box.
    public bool IntersectsRay(MyVector3 origin, MyVector3 direction, out float distance) {
        float near = 0.0f;
        float far = 1e6f;
        distance = 0.0f;

        if (!ClipSlab(origin.x, direction.x, min.x, max.x, ref near, ref far)) return false;
        if (!ClipSlab(origin.y, direction.y, min.y, max.y, ref near, ref far)) return false;
        if (!ClipSlab(origin.z, direction.z, min.z, max.z, ref near, ref far)) return false;

        distance = near;
        return true;
    }

    private static bool ClipSlab(float origin, float direction, float min, float max, ref float near, ref float far) {
        if (MyMath.Abs(direction) < MyMath.EPSILON) return origin >= min && origin <= max;

        float a = (min - origin) / direction;
        float b = (max - origin) / direction;
        near = MyMath.Max(near, MyMath.Min(a, b));
        far = MyMath.Min(far, MyMath.Max(a, b));
        return near <= far;
    }

    public bool IntersectsSphere(MyVector3 center, float radius) {
        MyVector3 closest = ClosestPoint(center);
        return (closest - center).SqrMagnitude() <= radius * radius;
    }
}
