using System.Collections.Generic;
using UnityEngine;

public class SpiderMan : MonoBehaviour
{
    public enum MoveState { Swinging, Jumping, Running, Caught }

    public List<Transform> anchors = new List<Transform>();
    public LineRenderer webLine;
    public DrOctopus drOctopus;
    public float gravity = 9.81f;
    public float ropeLength = 4.0f;
    public float damping = 0.05f;
    public float minEntryAngle = 0.6f;
    public float maxEntryAngle = 0.9f;
    public float runSpeed = 3.0f;
    public float groundHeight = 0.9f;
    public float jumpSpeed = 7.0f;
    public float minJumpTime = 0.7f;
    public float maxJumpTime = 1.2f;
    public float turnSpeed = 8.0f;
    public float pullSpeed = 1.5f;
    public float struggleAmplitude = 0.05f;
    public float struggleSpeed = 10.0f;
    public MyVector3 runAreaMin = new MyVector3(-4.0f, 0.9f, 2.0f);
    public MyVector3 runAreaMax = new MyVector3(4.0f, 0.9f, 5.0f);
    public MyVector3 holdPoint = new MyVector3(0.0f, 2.8f, 3.2f);
    public MyVector3[] grabOffsets =
    {
        new MyVector3(-0.3f, 0.25f, -0.1f),
        new MyVector3(0.3f, 0.25f, -0.1f),
        new MyVector3(-0.3f, -0.25f, -0.1f),
        new MyVector3(0.3f, -0.25f, -0.1f)
    };
    public uint seed = 0;

    private MoveState state = MoveState.Jumping;
    private MoveState nextState = MoveState.Swinging;
    private MyRandom random;
    private float stateTimer = 0.0f;
    private MyVector3 position;
    private MyVector3 velocity;
    private MyQuaternion rotation = MyQuaternion.IdentityQuaternion();
    private int anchorIndex = 0;
    private MyVector3 anchor;
    private MyVector3 swingDirection;
    private float swingAngle;
    private float swingVelocity;
    private MyVector3 runTarget;
    private float time = 0.0f;
    private MyVector3 center; // in Dr. Octopus space while caught

    public MoveState GetState()
    {
        return state;
    }

    public MyVector3 GetPosition()
    {
        return position;
    }

    public MyVector3 GetGrabPoint(int index)
    {
        MyQuaternion yaw = new MyQuaternion(MyVector3.Up(), drOctopus.GetHeading());
        return position + Rotation3D.QuaternionRot(grabOffsets[index], yaw);
    }

    public void Initialize()
    {
        if (seed == 0)
        {
            seed = (uint)System.DateTime.Now.Ticks;
        }
        random = new MyRandom(seed);
        position = UnityBridge.ToMyVector3(transform.position);
        ChooseNextMove();
    }

    public void StepSimulation(float dt)
    {
        time += dt;
        MyVector3 previous = position;

        if (state == MoveState.Swinging)
        {
            StepSwing(dt);
        }
        else if (state == MoveState.Jumping)
        {
            StepJump(dt);
        }
        else if (state == MoveState.Caught)
        {
            StepCaught(dt);
        }
        else
        {
            StepRun(dt);
        }

        UpdateRotation(position - previous, dt);
        transform.position = UnityBridge.ToUnity(position);
        transform.rotation = UnityBridge.ToUnity(rotation);
        UpdateWeb();
    }

    public void Catch()
    {
        state = MoveState.Caught;
        center = drOctopus.ToLocalPoint(position);
    }

    public void Escape()
    {
        position = drOctopus.ToWorldPoint(center);
        ChooseNextMove();
    }

    void ChooseNextMove()
    {
        if (random.Value() < 0.7f)
        {
            PrepareSwing();
        }
        else
        {
            PrepareRun();
        }
    }

    void PrepareSwing()
    {
        anchorIndex = (anchorIndex + 1 + random.Index(anchors.Count - 1)) % anchors.Count;
        anchor = UnityBridge.ToMyVector3(anchors[anchorIndex].position);

        float heading = random.Range(-0.8f, 0.8f);
        float side = random.Value() < 0.5f ? -1.0f : 1.0f;

        swingDirection = new MyVector3(MyMath.Cos(heading), 0.0f, MyMath.Sin(heading));
        swingAngle = side * random.Range(minEntryAngle, maxEntryAngle);
        StartJump(GetSwingPosition(), MoveState.Swinging);
    }

    void PrepareRun()
    {
        StartJump(RandomRunPoint(), MoveState.Running);
        runTarget = RandomRunPoint();
    }

    MyVector3 RandomRunPoint()
    {
        float x = random.Range(runAreaMin.x, runAreaMax.x);
        float z = random.Range(runAreaMin.z, runAreaMax.z);
        return new MyVector3(x, groundHeight, z);
    }

    void StartJump(MyVector3 landing, MoveState next)
    {
        state = MoveState.Jumping;
        nextState = next;

        float jumpTime = MyMath.Clamp(MyVector3.Distance(landing, position) / jumpSpeed, minJumpTime, maxJumpTime);
        stateTimer = jumpTime;
        velocity = (landing - position) / jumpTime + MyVector3.Up() * (0.5f * gravity * jumpTime);
    }

    void StepJump(float dt)
    {
        float stepTime = MyMath.Min(dt, stateTimer);
        position = position + velocity * stepTime - MyVector3.Up() * (0.5f * gravity * stepTime * stepTime);
        velocity = velocity - MyVector3.Up() * (gravity * stepTime);

        stateTimer -= dt;
        if (stateTimer > 0.0f)
        {
            return;
        }

        state = nextState;

        if (state == MoveState.Swinging)
        {
            MyVector3 tangent = swingDirection * MyMath.Cos(swingAngle) + MyVector3.Up() * MyMath.Sin(swingAngle);
            swingVelocity = MyMath.Clamp(MyVector3.Dot(velocity, tangent) / ropeLength, -0.6f, 0.6f);
            stateTimer = random.Range(2.0f, 5.0f);
        }
        else if (state == MoveState.Running)
        {
            stateTimer = random.Range(1.5f, 3.0f);
        }
    }

    MyVector3 GetSwingPosition()
    {
        return anchor + swingDirection * (ropeLength * MyMath.Sin(swingAngle)) - MyVector3.Up() * (ropeLength * MyMath.Cos(swingAngle));
    }

    void StepSwing(float dt)
    {
        float acceleration = -gravity / ropeLength * MyMath.Sin(swingAngle) - damping * swingVelocity;
        swingVelocity += acceleration * dt;
        swingAngle += swingVelocity * dt;

        position = GetSwingPosition();

        stateTimer -= dt;
        if (stateTimer <= 0.0f)
        {
            ChooseNextMove();
        }
    }

    void StepRun(float dt)
    {
        MyVector3 offset = runTarget - position;
        float distance = offset.Magnitude();
        float stepLength = runSpeed * dt;

        if (distance <= stepLength)
        {
            runTarget = RandomRunPoint();
        }
        else
        {
            position = position + offset * (stepLength / distance);
        }

        stateTimer -= dt;
        if (stateTimer <= 0.0f)
        {
            ChooseNextMove();
        }
    }

    void StepCaught(float dt)
    {
        MyVector3 offset = holdPoint - center;
        center = center + offset.Normalize() * MyMath.Min(pullSpeed * dt, offset.Magnitude());

        float shake = time * struggleSpeed;
        position = drOctopus.ToWorldPoint(center) + new MyVector3(MyMath.Sin(shake), MyMath.Sin(shake * 1.3f), 0.0f) * struggleAmplitude;
    }

    void UpdateRotation(MyVector3 displacement, float dt)
    {
        MyQuaternion target = rotation;

        if (state == MoveState.Caught)
        {
            target = new MyQuaternion(MyVector3.Up(), drOctopus.GetHeading() + MyMath.PI);
        }
        else if (displacement.x * displacement.x + displacement.z * displacement.z > 1e-6f)
        {
            target = new MyQuaternion(MyVector3.Up(), MyMath.Atan2(displacement.x, displacement.z));
        }

        if (MyQuaternion.ScalarProduct(rotation, target) < 0.0f)
        {
            target = MyQuaternion.ProductByScalar(target, -1.0f);
        }

        rotation = Interpolation.SLERP(rotation, target, MyMath.Clamp01(turnSpeed * dt)).Normalize();
    }

    void UpdateWeb()
    {
        webLine.enabled = state == MoveState.Swinging;

        if (webLine.enabled)
        {
            webLine.SetPosition(0, UnityBridge.ToUnity(anchor));
            webLine.SetPosition(1, UnityBridge.ToUnity(position + MyVector3.Up() * 0.75f));
        }
    }
}
