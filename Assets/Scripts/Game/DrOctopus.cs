using System.Collections.Generic;
using UnityEngine;

// Moves Dr. Octopus, on foot or lifted by his two lower arms (leg hover).
public class DrOctopus : MonoBehaviour
{
    public enum BodyMode { Grounded, Deploying, LegHover, Landing }

    public MechanicalArm leftArm;
    public MechanicalArm rightArm;
    public Transform viewCamera;
    public List<Transform> groundObjects = new List<Transform>();
    public float walkSpeed = 2.0f;
    public float hoverSpeed = 2.5f;
    public float acceleration = 8.0f;
    public float turnSpeed = 6.0f;
    public float hoverTurnSpeed = 2.2f;
    public MyVector3 moveAreaMin = new MyVector3(-6.0f, 0.0f, -1.0f);
    public MyVector3 moveAreaMax = new MyVector3(4.0f, 0.0f, 6.5f);
    public float hoverHeight = 1.3f;
    public float hoverTime = 0.8f;
    public float bodySmoothing = 8.0f;
    public float bodyFollow = 0.25f;
    public float footSide = 1.5f;
    public float footForward = 0.2f;
    public float footHeight = 0.38f;
    public float stepDistance = 0.6f;
    public float stepTime = 0.22f;
    public float stepHeight = 0.45f;
    public float stepLead = 0.2f;
    public float deployTime = 0.7f;
    public float rayHeight = 4.0f;
    public float gridCell = 0.1f; // size of the cells of the baked ground heights
    public bool showGizmos = true;

    private BodyMode mode = BodyMode.Grounded;
    private ProceduralLeg leftLeg = new ProceduralLeg();
    private ProceduralLeg rightLeg = new ProceduralLeg();
    private List<MyMeshCollider> groundMeshes = new List<MyMeshCollider>();
    private float[] heights; // ground height of each grid cell
    private int gridWidth = 0;
    private int gridDepth = 0;
    private MyVector3 gridMin;
    private MyVector3 moveInput;
    private MyVector3 velocity;
    private MyVector3 center; // point on the ground moved by the player
    private float heading = 0.0f;
    private float roll = 0.0f;
    private float hoverAmount = 0.0f; // 0 on foot, 1 lifted
    private MyVector3 position;
    private MyQuaternion rotation = MyQuaternion.IdentityQuaternion();

    public BodyMode GetMode()
    {
        return mode;
    }

    public float GetHeading()
    {
        return heading;
    }

    public MyQuaternion GetRotation()
    {
        return rotation;
    }

    public MyVector3 GetPosition()
    {
        return position;
    }

    // Height of his feet over the roof.
    public float GetHeight()
    {
        return position.y;
    }

    public MyVector3 ToWorldPoint(MyVector3 point)
    {
        return position + Rotation3D.QuaternionRot(point, rotation);
    }

    public MyVector3 ToLocalPoint(MyVector3 point)
    {
        return ToLocalDirection(point - position);
    }

    public MyVector3 ToLocalDirection(MyVector3 direction)
    {
        return Rotation3D.QuaternionRot(direction, rotation.Conjugate());
    }

    public void Initialize()
    {
        groundMeshes.Clear();
        for (int index = 0; index < groundObjects.Count; index++)
        {
            if (groundObjects[index] == null || groundObjects[index].GetComponent<MeshFilter>() == null)
            {
                continue; // deleted from the scene, or without a mesh
            }

            groundMeshes.Add(new MyMeshCollider(groundObjects[index]));
        }

        BakeHeights();

        position = UnityBridge.ToMyVector3(transform.position);
        center = position;
    }

    // x is right and z is forward, as seen from the camera.
    public void SetMoveInput(float x, float z)
    {
        MyVector3 forward = UnityBridge.ToMyVector3(viewCamera.forward);
        forward = new MyVector3(forward.x, 0.0f, forward.z).Normalize();
        MyVector3 right = MyVector3.Cross(MyVector3.Up(), forward);
        moveInput = (right * x + forward * z).Normalize();
    }

    public void ToggleLegHover()
    {
        if (mode == BodyMode.Grounded)
        {
            mode = BodyMode.Deploying;
            leftArm.StartWalking(new MyVector3(-footSide, footHeight - hoverHeight, footForward));
            rightArm.StartWalking(new MyVector3(footSide, footHeight - hoverHeight, footForward));
            leftLeg.StartStep(leftArm.GetTipPosition(), deployTime);
            rightLeg.StartStep(rightArm.GetTipPosition(), deployTime);
        }
        else if (mode == BodyMode.LegHover)
        {
            mode = BodyMode.Landing;
        }
    }

    public void StepSimulation(float dt)
    {
        MoveCenter(dt);

        if (mode != BodyMode.Grounded)
        {
            StepLegs(dt);
        }

        UpdateMode(dt);
        UpdateBody(dt);

        if (mode != BodyMode.Grounded)
        {
            leftArm.SetFootTarget(leftLeg.GetFootPosition() + MyVector3.Up() * footHeight);
            rightArm.SetFootTarget(rightLeg.GetFootPosition() + MyVector3.Up() * footHeight);
        }
    }

    void MoveCenter(float dt)
    {
        float speed = 0.0f;
        if (mode == BodyMode.Grounded)
        {
            speed = walkSpeed;
        }
        else if (mode == BodyMode.LegHover)
        {
            speed = hoverSpeed;
        }

        velocity = velocity + (moveInput * speed - velocity) * MyMath.Clamp01(acceleration * dt);
        center = center + velocity * dt;
        center.x = MyMath.Clamp(center.x, moveAreaMin.x, moveAreaMax.x);
        center.z = MyMath.Clamp(center.z, moveAreaMin.z, moveAreaMax.z);

        if (speed > 0.0f && moveInput.SqrMagnitude() > 0.0f)
        {
            float turn = MyMath.WrapAngle(MyMath.Atan2(moveInput.x, moveInput.z) - heading);
            float maxTurn = (mode == BodyMode.LegHover ? hoverTurnSpeed : turnSpeed) * dt;
            heading = MyMath.WrapAngle(heading + MyMath.Clamp(turn * MyMath.Clamp01(bodySmoothing * dt), -maxTurn, maxTurn));
        }
    }

    void StepLegs(float dt)
    {
        MyVector3 leftTarget = GetFootTarget(-footSide);
        MyVector3 rightTarget = GetFootTarget(footSide);

        if (mode == BodyMode.LegHover && leftLeg.IsGrounded() && rightLeg.IsGrounded())
        {
            float leftDistance = MyVector3.Distance(leftLeg.GetFootPosition(), leftTarget);
            float rightDistance = MyVector3.Distance(rightLeg.GetFootPosition(), rightTarget);

            if (leftDistance > stepDistance && leftDistance >= rightDistance)
            {
                leftLeg.StartStep(leftLeg.GetFootPosition(), stepTime);
            }
            else if (rightDistance > stepDistance)
            {
                rightLeg.StartStep(rightLeg.GetFootPosition(), stepTime);
            }
        }

        leftLeg.StepSimulation(dt, leftTarget, stepHeight);
        rightLeg.StepSimulation(dt, rightTarget, stepHeight);
    }

    // Target point attached to the body, projected on the ground. It leads the movement so the foot lands ahead.
    MyVector3 GetFootTarget(float side)
    {
        MyQuaternion yaw = new MyQuaternion(MyVector3.Up(), heading);
        MyVector3 target = center + Rotation3D.QuaternionRot(new MyVector3(side, 0.0f, footForward), yaw) + velocity * stepLead;
        return CastToGround(target);
    }

    MyVector3 CastToGround(MyVector3 point)
    {
        MyVector3 origin = new MyVector3(point.x, rayHeight, point.z);
        return origin - MyVector3.Up() * CastToGround(origin, -MyVector3.Up(), rayHeight);
    }

    // Distance along the ray to the closest ground box, or maxDistance if there is none before.
    public float CastToGround(MyVector3 origin, MyVector3 direction, float maxDistance)
    {
        float closest = maxDistance;

        for (int index = 0; index < groundMeshes.Count; index++)
        {
            float distance;
            if (groundMeshes[index].IntersectsRay(origin, direction, out distance))
            {
                closest = MyMath.Min(closest, distance);
            }
        }

        return closest;
    }

    // Casts a ray down from every cell once, so the arms can check many points each frame.
    void BakeHeights()
    {
        MyVector3 min = new MyVector3(1e6f, 0.0f, 1e6f);
        MyVector3 max = new MyVector3(-1e6f, -1e6f, -1e6f);

        for (int index = 0; index < groundMeshes.Count; index++)
        {
            MyAABB bounds = groundMeshes[index].GetBounds();
            min = new MyVector3(MyMath.Min(min.x, bounds.min.x), 0.0f, MyMath.Min(min.z, bounds.min.z));
            max = new MyVector3(MyMath.Max(max.x, bounds.max.x), MyMath.Max(max.y, bounds.max.y), MyMath.Max(max.z, bounds.max.z));
        }

        gridMin = min;
        gridWidth = MyMath.Floor((max.x - min.x) / gridCell) + 2;
        gridDepth = MyMath.Floor((max.z - min.z) / gridCell) + 2;
        heights = new float[gridWidth * gridDepth];

        for (int row = 0; row < gridDepth; row++)
        {
            for (int column = 0; column < gridWidth; column++)
            {
                MyVector3 origin = new MyVector3(min.x + column * gridCell, max.y + 1.0f, min.z + row * gridCell);
                float distance = CastToGround(origin, -MyVector3.Up(), 100.0f);
                heights[row * gridWidth + column] = distance < 100.0f ? origin.y - distance : 0.0f;
            }
        }
    }

    // Ground height under a point, interpolated between the four closest cells.
    public float GetGroundHeight(MyVector3 point)
    {
        if (gridWidth < 2 || gridDepth < 2)
        {
            return 0.0f;
        }

        float x = MyMath.Clamp((point.x - gridMin.x) / gridCell, 0.0f, gridWidth - 1.001f);
        float z = MyMath.Clamp((point.z - gridMin.z) / gridCell, 0.0f, gridDepth - 1.001f);
        int column = MyMath.Floor(x);
        int row = MyMath.Floor(z);
        int index = row * gridWidth + column;

        float near = MyMath.Lerp(heights[index], heights[index + 1], x - column);
        float far = MyMath.Lerp(heights[index + gridWidth], heights[index + gridWidth + 1], x - column);
        return MyMath.Lerp(near, far, z - row);
    }

    void UpdateMode(float dt)
    {
        float change = dt / hoverTime;

        if (mode == BodyMode.Deploying && leftLeg.IsGrounded() && rightLeg.IsGrounded())
        {
            hoverAmount = MyMath.Min(hoverAmount + change, 1.0f);
            if (hoverAmount >= 1.0f)
            {
                mode = BodyMode.LegHover;
            }
        }
        else if (mode == BodyMode.Landing)
        {
            hoverAmount = MyMath.Max(hoverAmount - change, 0.0f);
            if (hoverAmount <= 0.0f)
            {
                mode = BodyMode.Grounded;
                leftArm.StopWalking();
                rightArm.StopWalking();
            }
        }
    }

    void UpdateBody(float dt)
    {
        MyVector3 left = leftLeg.GetFootPosition();
        MyVector3 right = rightLeg.GetFootPosition();
        MyVector3 average = (left + right) * 0.5f;
        float lift = MyMath.SmoothStep(hoverAmount);

        MyVector3 ground = CastToGround(center);
        MyVector3 hover = new MyVector3(
            MyMath.Lerp(center.x, average.x, bodyFollow),
            average.y + hoverHeight,
            MyMath.Lerp(center.z, average.z, bodyFollow));
        MyVector3 target = MyVector3.Lerp(ground, hover, lift);

        MyVector3 side = right - left;
        float width = new MyVector3(side.x, 0.0f, side.z).Magnitude();
        float targetRoll = MyMath.Atan2(side.y, width) * lift;

        float t = MyMath.Clamp01(bodySmoothing * dt);
        position = position + (target - position) * t;
        roll += (targetRoll - roll) * t;
        rotation = MyQuaternion.Multiply(new MyQuaternion(MyVector3.Up(), heading), new MyQuaternion(MyVector3.Forward(), roll));

        transform.position = UnityBridge.ToUnity(position);
        transform.rotation = UnityBridge.ToUnity(rotation);
    }

    void OnDrawGizmos()
    {
        if (!showGizmos || groundMeshes.Count == 0)
        {
            return;
        }

        DrawBodyGizmos();

        if (mode != BodyMode.Grounded)
        {
            DrawLegGizmos(leftLeg, -footSide, "LEFT");
            DrawLegGizmos(rightLeg, footSide, "RIGHT");
            DrawHoverGizmos();
        }
    }

    // Ground ray, velocity and facing direction.
    void DrawBodyGizmos()
    {
        MyVector3 up = MyVector3.Up();
        MyVector3 ground = CastToGround(center);
        MyVector3 facing = Rotation3D.QuaternionRot(MyVector3.Forward(), new MyQuaternion(up, heading));

        MyGizmos.Line(position + up, ground, Color.green);
        MyGizmos.Sphere(ground, 0.08f, Color.green);
        MyGizmos.Line(position + up, position + up + velocity * 0.6f, Color.blue);
        MyGizmos.Line(position + up, position + up + facing * 0.8f, Color.white);

        string tilt = (roll * MyMath.RAD_TO_DEG).ToString("0");
        string speed = velocity.Magnitude().ToString("0.0");
        MyGizmos.Label(position + up * 2.6f, mode + "\nspeed " + speed + " m/s\ntilt " + tilt + " deg", Color.white);
    }

    // Ray from the body target to the ground, step limit around it and the foot, green if it is grounded.
    void DrawLegGizmos(ProceduralLeg leg, float side, string label)
    {
        MyVector3 target = GetFootTarget(side);
        MyVector3 foot = leg.GetFootPosition();
        MyVector3 origin = new MyVector3(target.x, position.y + 1.0f, target.z);
        Color footColor = leg.IsGrounded() ? Color.green : Color.red;
        float distance = MyVector3.Distance(foot, target);

        MyGizmos.Sphere(origin, 0.06f, Color.yellow);
        MyGizmos.Line(origin, target, Color.yellow);
        MyGizmos.Circle(target, stepDistance, Color.yellow);
        MyGizmos.Line(foot, target, distance > stepDistance ? Color.red : Color.white);
        MyGizmos.Sphere(foot, 0.1f, footColor);

        string status = leg.IsGrounded() ? "grounded" : "stepping";
        MyGizmos.Label(foot + MyVector3.Up() * 0.25f, label + " " + status + "\n" + distance.ToString("0.00") + " / " + stepDistance.ToString("0.00") + " m", footColor);
    }

    // Average of the feet and the height offset that lifts the body.
    void DrawHoverGizmos()
    {
        MyVector3 left = leftLeg.GetFootPosition();
        MyVector3 right = rightLeg.GetFootPosition();
        MyVector3 average = (left + right) * 0.5f;

        MyGizmos.Line(left, right, Color.cyan);
        MyGizmos.Sphere(average, 0.08f, Color.cyan);
        MyGizmos.Line(average, average + MyVector3.Up() * hoverHeight, Color.cyan);
    }
}
