using UnityEngine;

public static class UnityBridge {

    public static Vector3 ToUnity(MyVector3 v) { return new Vector3(v.x, v.y, v.z); }
    public static Quaternion ToUnity(MyQuaternion q) { return new Quaternion(q.x, q.y, q.z, q.w); }
    public static MyVector3 ToMyVector3(Vector3 v) { return new MyVector3(v.x, v.y, v.z); }
    public static MyVector2 ToMyVector2(Vector3 v) { return new MyVector2(v.x, v.y); }
    public static MyQuaternion ToMyQuaternion(Quaternion q) { return new MyQuaternion(q.w, q.x, q.y, q.z); }
}
