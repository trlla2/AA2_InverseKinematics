using UnityEngine;

// Orbits behind Dr. Octopus. His heading gives the yaw and the mouse height gives the pitch.
public class ThirdPersonCamera : MonoBehaviour
{
    public DrOctopus target;
    public float distance = 8.0f;
    public float lookHeight = 2.0f; // point over his feet that the camera looks at
    public float followSpeed = 6.0f;
    public float yawSpeed = 6.0f;
    public float pitchSpeed = 8.0f;
    public float lookUpPitch = -20.0f; // degrees with the mouse at the top of the screen
    public float centerPitch = 17.0f;
    public float lookDownPitch = 50.0f; // with the mouse at the bottom
    public float groundMargin = 0.5f;

    private float yaw = 0.0f;
    private float pitch = 0.0f;
    private float currentDistance = 0.0f;
    private MyVector3 focus;
    private bool started = false;

    // After GameManager has moved him.
    void LateUpdate()
    {
        MyVector2 mouse = UnityBridge.ToMyVector2(Input.mousePosition);
        StepCamera(2.0f * mouse.y / Screen.height - 1.0f, Time.deltaTime);
    }

    // pointer is the mouse height, from -1 to 1 across the screen.
    public void StepCamera(float pointer, float dt)
    {
        MyVector3 targetFocus = target.GetPosition() + MyVector3.Up() * lookHeight;
        float targetPitch = GetPitch(MyMath.Clamp(pointer, -1.0f, 1.0f));

        if (!started)
        {
            yaw = target.GetHeading();
            pitch = targetPitch;
            focus = targetFocus;
            currentDistance = distance;
            started = true;
        }

        yaw += MyMath.WrapAngle(target.GetHeading() - yaw) * MyMath.Clamp01(yawSpeed * dt);
        pitch += (targetPitch - pitch) * MyMath.Clamp01(pitchSpeed * dt);
        focus = focus + (targetFocus - focus) * MyMath.Clamp01(followSpeed * dt);

        // The position comes from the rotation, so they can not disagree while he turns.
        MyQuaternion rotation = MyQuaternion.Multiply(new MyQuaternion(MyVector3.Up(), yaw), new MyQuaternion(MyVector3.Right(), pitch));
        MyVector3 back = Rotation3D.QuaternionRot(-MyVector3.Forward(), rotation);
        MyVector3 position = focus + back * GetFreeDistance(back, dt);
        position.y = MyMath.Max(position.y, target.GetGroundHeight(position) + groundMargin);

        transform.position = UnityBridge.ToUnity(position);
        transform.rotation = UnityBridge.ToUnity(rotation);
    }

    float GetPitch(float pointer)
    {
        float edge = pointer > 0.0f ? lookUpPitch : lookDownPitch;
        return MyMath.Lerp(centerPitch, edge, MyMath.Abs(pointer)) / MyMath.RAD_TO_DEG;
    }

    // Gets closer at once if the ground is in the way, and goes back smoothly.
    float GetFreeDistance(MyVector3 back, float dt)
    {
        float free = MyMath.Max(target.CastToGround(focus, back, distance + groundMargin) - groundMargin, 1.0f);
        currentDistance += (distance - currentDistance) * MyMath.Clamp01(followSpeed * dt);
        currentDistance = MyMath.Min(currentDistance, free);
        return currentDistance;
    }
}
