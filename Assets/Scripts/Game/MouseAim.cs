using UnityEngine;

// Turns the mouse into a point for the arms. A cone from the camera decides if they go to Spider-Man instead.
[System.Serializable]
public class MouseAim
{
    public float coneWidth = 2.5f; // diameter of the cone when it reaches Dr. Octopus
    public float aimDistance = 2.2f; // depth of the mouse point, in front of Dr. Octopus

    private float pointerX = 0.0f; // from -1 to 1 across the screen
    private float pointerY = 0.0f;
    private MyVector3 origin;
    private MyVector3 direction;
    private MyVector3 point;
    private float referenceDistance = 1.0f;
    private bool onSpiderMan = false;

    public void SetPointer(float x, float y)
    {
        pointerX = MyMath.Clamp(x, -1.0f, 1.0f);
        pointerY = MyMath.Clamp(y, -1.0f, 1.0f);
    }

    public MyVector3 GetPoint()
    {
        return point;
    }

    public bool IsOnSpiderMan()
    {
        return onSpiderMan;
    }

    public void StepSimulation(DrOctopus drOctopus, SpiderMan spiderMan)
    {
        CastRay(drOctopus.viewCamera);
        referenceDistance = MyVector3.Distance(origin, drOctopus.GetPosition());
        point = FindPoint(drOctopus);
        onSpiderMan = IsInsideCone(spiderMan.GetPosition());
    }

    // Ray that leaves the camera through the mouse position.
    void CastRay(Transform viewCamera)
    {
        Camera camera = viewCamera.GetComponent<Camera>();
        float halfAngle = camera.fieldOfView * 0.5f / MyMath.RAD_TO_DEG;
        float height = MyMath.Sin(halfAngle) / MyMath.Cos(halfAngle);
        MyVector3 right = UnityBridge.ToMyVector3(viewCamera.right) * (pointerX * height * camera.aspect);
        MyVector3 up = UnityBridge.ToMyVector3(viewCamera.up) * (pointerY * height);

        origin = UnityBridge.ToMyVector3(viewCamera.position);
        direction = (UnityBridge.ToMyVector3(viewCamera.forward) + right + up).Normalize();
    }

    // The ray stops at a vertical plane that faces the camera, or before if it hits the ground.
    MyVector3 FindPoint(DrOctopus drOctopus)
    {
        MyVector3 front = drOctopus.ToWorldPoint(MyVector3.Forward() * aimDistance);
        MyVector3 normal = new MyVector3(front.x - origin.x, 0.0f, front.z - origin.z).Normalize();
        float approach = MyMath.Max(MyVector3.Dot(direction, normal), 0.1f);
        float distance = MyVector3.Dot(front - origin, normal) / approach;

        return origin + direction * drOctopus.CastToGround(origin, direction, distance);
    }

    bool IsInsideCone(MyVector3 position)
    {
        MyVector3 offset = position - origin;
        float depth = MyVector3.Dot(offset, direction);

        if (depth <= 0.0f)
        {
            return false;
        }

        return MyVector3.Distance(offset, direction * depth) <= GetRadius(depth);
    }

    float GetRadius(float depth)
    {
        return coneWidth * 0.5f * depth / referenceDistance;
    }

    // Cone, red if Spider-Man is inside, and point under the mouse.
    public void DrawGizmos(Transform viewCamera, MyVector3 spiderPosition)
    {
        Color color = onSpiderMan ? Color.red : Color.green;
        MyVector3 side = UnityBridge.ToMyVector3(viewCamera.right);
        MyVector3 up = MyVector3.Cross(direction, side).Normalize();
        MyVector3 right = MyVector3.Cross(up, direction);
        float depth = onSpiderMan ? MyVector3.Dot(spiderPosition - origin, direction) : MyVector3.Distance(origin, point);
        float radius = GetRadius(depth);
        MyVector3 end = origin + direction * depth;

        MyGizmos.Ring(end, right * radius, up * radius, color);
        MyGizmos.Line(origin, end + right * radius, color);
        MyGizmos.Line(origin, end - right * radius, color);
        MyGizmos.Line(origin, end + up * radius, color);
        MyGizmos.Line(origin, end - up * radius, color);
        MyGizmos.Sphere(point, 0.08f, color);
        MyGizmos.Label(end + up * radius, onSpiderMan ? "LOCKED: Spider-Man" : "Mouse", color);
    }
}
