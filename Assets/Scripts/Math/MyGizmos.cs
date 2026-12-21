using UnityEngine;

// Debug drawing with the own math types. Only visible in the Editor, with the Gizmos button on.
public static class MyGizmos
{
    public static void Line(MyVector3 from, MyVector3 to, Color color)
    {
        Gizmos.color = color;
        Gizmos.DrawLine(UnityBridge.ToUnity(from), UnityBridge.ToUnity(to));
    }

    public static void Sphere(MyVector3 center, float radius, Color color)
    {
        Gizmos.color = color;
        Gizmos.DrawSphere(UnityBridge.ToUnity(center), radius);
    }

    public static void WireSphere(MyVector3 center, float radius, Color color)
    {
        Gizmos.color = color;
        Gizmos.DrawWireSphere(UnityBridge.ToUnity(center), radius);
    }

    // Horizontal circle.
    public static void Circle(MyVector3 center, float radius, Color color)
    {
        const int SEGMENTS = 48;
        MyVector3 previous = center + MyVector3.Right() * radius;

        for (int index = 1; index <= SEGMENTS; index++)
        {
            float angle = MyMath.TWO_PI * index / SEGMENTS;
            MyVector3 next = center + new MyVector3(MyMath.Cos(angle), 0.0f, MyMath.Sin(angle)) * radius;
            Line(previous, next, color);
            previous = next;
        }
    }

    public static void Label(MyVector3 position, string text, Color color)
    {
#if UNITY_EDITOR
        GUIStyle style = new GUIStyle();
        style.normal.textColor = color;
        style.fontSize = 13;
        style.fontStyle = FontStyle.Bold;
        UnityEditor.Handles.Label(UnityBridge.ToUnity(position), text, style);
#endif
    }
}
