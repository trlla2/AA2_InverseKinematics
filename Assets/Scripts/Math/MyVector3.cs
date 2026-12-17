[System.Serializable]
public struct MyVector3 {

    public float x, y, z;

    public MyVector3(float x, float y, float z) {
        this.x = x;
        this.y = y;
        this.z = z;
    }

    public static MyVector3 Zero() { return new MyVector3(0.0f, 0.0f, 0.0f); }
    public static MyVector3 One() { return new MyVector3(1.0f, 1.0f, 1.0f); }
    public static MyVector3 Up() { return new MyVector3(0.0f, 1.0f, 0.0f); }
    public static MyVector3 Right() { return new MyVector3(1.0f, 0.0f, 0.0f); }
    public static MyVector3 Forward() { return new MyVector3(0.0f, 0.0f, 1.0f); }

    public static MyVector3 operator +(MyVector3 a, MyVector3 b) { return Sum(a, b); }
    public static MyVector3 operator -(MyVector3 a, MyVector3 b) { return Subtract(a, b); }
    public static MyVector3 operator -(MyVector3 a) { return new MyVector3(-a.x, -a.y, -a.z); }
    public static MyVector3 operator *(MyVector3 a, float s) { return ProductByScalar(a, s); }
    public static MyVector3 operator *(float s, MyVector3 a) { return ProductByScalar(a, s); }
    public static MyVector3 operator /(MyVector3 a, float s) { return ProductByScalar(a, 1.0f / s); }

    public static MyVector3 Sum(MyVector3 a, MyVector3 b) {
        return new MyVector3(a.x + b.x, a.y + b.y, a.z + b.z);
    }

    public static MyVector3 Subtract(MyVector3 a, MyVector3 b) {
        return new MyVector3(a.x - b.x, a.y - b.y, a.z - b.z);
    }

    public static MyVector3 ProductByScalar(MyVector3 a, float s) {
        return new MyVector3(a.x * s, a.y * s, a.z * s);
    }

    public static float Dot(MyVector3 a, MyVector3 b) {
        return a.x * b.x + a.y * b.y + a.z * b.z;
    }

    public static MyVector3 Cross(MyVector3 a, MyVector3 b) {
        return new MyVector3(
            a.y * b.z - a.z * b.y,
            a.z * b.x - a.x * b.z,
            a.x * b.y - a.y * b.x);
    }

    public static float Distance(MyVector3 a, MyVector3 b) {
        return Subtract(a, b).Magnitude();
    }

    public static MyVector3 Lerp(MyVector3 a, MyVector3 b, float t) {
        return new MyVector3(MyMath.Lerp(a.x, b.x, t), MyMath.Lerp(a.y, b.y, t), MyMath.Lerp(a.z, b.z, t));
    }

    public float SqrMagnitude() {
        return x * x + y * y + z * z;
    }

    public float Magnitude() {
        return MyMath.Sqrt(SqrMagnitude());
    }

    public MyVector3 Normalize() {
        float magnitude = Magnitude();
        if (magnitude < 1e-8f) return Zero();
        return new MyVector3(x / magnitude, y / magnitude, z / magnitude);
    }
}
