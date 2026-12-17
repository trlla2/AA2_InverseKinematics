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

    public bool IntersectsSphere(MyVector3 center, float radius) {
        MyVector3 closest = ClosestPoint(center);
        return (closest - center).SqrMagnitude() <= radius * radius;
    }
}
