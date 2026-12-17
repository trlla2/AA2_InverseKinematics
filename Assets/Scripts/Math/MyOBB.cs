// Oriented box: a centre, half sizes along its own axes and a rotation.
public struct MyOBB {

    public MyVector3 center;
    public MyVector3 halfSize;
    public MyQuaternion rotation;

    public MyOBB(MyVector3 center, MyVector3 halfSize, MyQuaternion rotation) {
        this.center = center;
        this.halfSize = halfSize;
        this.rotation = rotation;
    }

    public MyVector3 AxisX() { return Rotation3D.QuaternionRot(MyVector3.Right(), rotation); }
    public MyVector3 AxisY() { return Rotation3D.QuaternionRot(MyVector3.Up(), rotation); }
    public MyVector3 AxisZ() { return Rotation3D.QuaternionRot(MyVector3.Forward(), rotation); }

    // World point -> box space, where the box is the axis-aligned box [-halfSize, halfSize].
    public MyVector3 ToLocal(MyVector3 p) {
        return Rotation3D.QuaternionRot(p - center, rotation.Conjugate());
    }

    public bool IntersectsSphere(MyVector3 sphereCenter, float radius) {
        MyAABB local = new MyAABB(-halfSize, halfSize);
        return local.IntersectsSphere(ToLocal(sphereCenter), radius);
    }

    // Lowest world height of the box (to test it against the floor).
    public float LowestY() {
        MyVector3 ax = AxisX();
        MyVector3 ay = AxisY();
        MyVector3 az = AxisZ();
        return center.y - (halfSize.x * MyMath.Abs(ax.y) + halfSize.y * MyMath.Abs(ay.y) + halfSize.z * MyMath.Abs(az.y));
    }

    // Separating axis test between two oriented boxes: 3 face axes of each box + 9 edge cross products.
    public bool IntersectsBox(MyOBB other) {
        MyVector3 a0 = AxisX();
        MyVector3 a1 = AxisY();
        MyVector3 a2 = AxisZ();
        MyVector3 b0 = other.AxisX();
        MyVector3 b1 = other.AxisY();
        MyVector3 b2 = other.AxisZ();
        MyVector3 d = other.center - center;

        if (Separated(a0, d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(a1, d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(a2, d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(b0, d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(b1, d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(b2, d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(MyVector3.Cross(a0, b0), d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(MyVector3.Cross(a0, b1), d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(MyVector3.Cross(a0, b2), d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(MyVector3.Cross(a1, b0), d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(MyVector3.Cross(a1, b1), d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(MyVector3.Cross(a1, b2), d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(MyVector3.Cross(a2, b0), d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(MyVector3.Cross(a2, b1), d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        if (Separated(MyVector3.Cross(a2, b2), d, a0, a1, a2, halfSize, b0, b1, b2, other.halfSize)) return false;
        return true;
    }

    private static bool Separated(MyVector3 axis, MyVector3 d,
                                  MyVector3 a0, MyVector3 a1, MyVector3 a2, MyVector3 ha,
                                  MyVector3 b0, MyVector3 b1, MyVector3 b2, MyVector3 hb) {
        if (axis.SqrMagnitude() < 1e-8f) return false;      // parallel edges: covered by the face axes
        float ra = ha.x * MyMath.Abs(MyVector3.Dot(a0, axis)) + ha.y * MyMath.Abs(MyVector3.Dot(a1, axis)) + ha.z * MyMath.Abs(MyVector3.Dot(a2, axis));
        float rb = hb.x * MyMath.Abs(MyVector3.Dot(b0, axis)) + hb.y * MyMath.Abs(MyVector3.Dot(b1, axis)) + hb.z * MyMath.Abs(MyVector3.Dot(b2, axis));
        return MyMath.Abs(MyVector3.Dot(d, axis)) > ra + rb;
    }
}
