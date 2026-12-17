[System.Serializable]
public struct MyVector2 {

    public float x, y;

    public MyVector2(float x, float y) {
        this.x = x;
        this.y = y;
    }

    public static MyVector2 operator +(MyVector2 a, MyVector2 b) { return new MyVector2(a.x + b.x, a.y + b.y); }
    public static MyVector2 operator -(MyVector2 a, MyVector2 b) { return new MyVector2(a.x - b.x, a.y - b.y); }
    public static MyVector2 operator -(MyVector2 a) { return new MyVector2(-a.x, -a.y); }
    public static MyVector2 operator *(MyVector2 a, float s) { return new MyVector2(a.x * s, a.y * s); }
    public static MyVector2 operator *(float s, MyVector2 a) { return new MyVector2(a.x * s, a.y * s); }

    public float Magnitude() {
        return MyMath.Sqrt(x * x + y * y);
    }
}
