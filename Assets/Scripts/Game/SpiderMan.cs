using System.Collections.Generic;
using UnityEngine;

// Moves Spider-Man: idle, run and swing. The swing clips drive his height with their own root movement.
public class SpiderMan : MonoBehaviour
{
    public enum MoveState { Idle, Running, SwingStart, Swinging, SwingEnd, Caught }

    public List<Transform> anchors = new List<Transform>();
    public LineRenderer webLine;
    public DrOctopus drOctopus;
    public Animator animator;
    public Transform model;
    public Transform hips;
    public Transform webHand;
    public float gravity = 9.81f;
    public float ropeLength = 4.0f;
    public float damping = 0.05f;
    public float minEntryAngle = 0.5f;
    public float maxEntryAngle = 0.75f;
    public float runSpeed = 3.0f;
    public float runClipSpeed = 4.0f;
    public float groundHeight = 0.97f;
    public float crouchHeight = 0.45f;
    public float swingStartTime = 1.5f;
    public float swingEndTime = 1.5f;
    public float landingDistance = 3.5f;
    public float turnSpeed = 8.0f;
    public float pullSpeed = 1.5f;
    public float struggleAmplitude = 0.05f;
    public float struggleSpeed = 10.0f;
    public MyVector3 runAreaMin = new MyVector3(-4.0f, 0.0f, 2.0f);
    public MyVector3 runAreaMax = new MyVector3(4.0f, 0.0f, 5.0f);
    public MyVector3 holdPoint = new MyVector3(0.0f, 2.8f, 3.2f);
    public MyVector3[] grabOffsets =
    {
        new MyVector3(-0.3f, 0.45f, -0.1f),
        new MyVector3(0.3f, 0.45f, -0.1f),
        new MyVector3(-0.3f, 0.0f, -0.1f),
        new MyVector3(0.3f, 0.0f, -0.1f)
    };

    // Body movement measured in the clips, at equal intervals. BuildSpiderMan fills them.
    public float swingStartLength = 2.03f;
    public float[] swingStartHeight = { 0.0f, 0.0f };
    public float[] swingStartForward = { 0.0f, 1.0f };
    public float swingEndLength = 1.87f;
    public float[] swingEndHeight = { 0.0f, 0.0f };
    public float[] swingEndForward = { 0.0f, 1.0f };
    public float takeOff = 0.5f; // normalized time when he leaves the ground in SwingStart
    public float landing = 0.65f; // normalized time when he touches the ground in SwingEnd
    public float webShot = 0.22f; // normalized time when he shoots the web in SwingStart
    public uint seed = 0;

    private MoveState state = MoveState.Idle;
    private MoveState nextState = MoveState.Idle;
    private MyRandom random;
    private float stateTimer = 0.0f;
    private MyVector3 position; // his hips
    private MyVector3 velocity;
    private MyVector3 facing = new MyVector3(0.0f, 0.0f, -1.0f);
    private MyQuaternion rotation = MyQuaternion.IdentityQuaternion();
    private MyVector3 moveStart;
    private MyVector3 moveEnd;
    private float moveProgress = 0.0f; // normalized time of SwingStart and SwingEnd
    private MyVector3 anchor;
    private MyVector3 swingDirection;
    private float swingAngle;
    private float swingVelocity;
    private MyVector3 runTarget;
    private float airAmount = 0.0f; // 0 model on the ground, 1 model fixed by the hips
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
        position.y = groundHeight;
        PrepareIdle();
    }

    public void StepSimulation(float dt)
    {
        time += dt;
        MyVector3 previous = position;

        if (state == MoveState.Idle)
        {
            StepIdle(dt);
        }
        else if (state == MoveState.Running)
        {
            StepRun(dt);
        }
        else if (state == MoveState.SwingStart)
        {
            StepSwingStart(dt);
        }
        else if (state == MoveState.Swinging)
        {
            StepSwing(dt);
        }
        else if (state == MoveState.SwingEnd)
        {
            StepSwingEnd(dt);
        }
        else
        {
            StepCaught(dt);
        }

        velocity = (position - previous) / dt;
        airAmount += MyMath.Clamp((IsOnGround() ? 0.0f : 1.0f) - airAmount, -6.0f * dt, 6.0f * dt);

        UpdateRotation(dt);
        transform.position = UnityBridge.ToUnity(position);
        transform.rotation = UnityBridge.ToUnity(rotation);
        UpdateAnimator();
    }

    // After the Animator has posed the bones.
    void LateUpdate()
    {
        UpdateModel();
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
        PrepareSwingEnd();
    }

    // The swing clips begin (SwingStart) or finish (SwingEnd) with his feet on the roof.
    bool IsOnGround()
    {
        if (state == MoveState.SwingStart)
        {
            return moveProgress < takeOff;
        }
        if (state == MoveState.SwingEnd)
        {
            return moveProgress > landing;
        }

        return state == MoveState.Idle || state == MoveState.Running;
    }

    void ChooseNextMove()
    {
        float choice = random.Value();

        if (choice < 0.7f)
        {
            PrepareSwingStart();
        }
        else if (choice < 0.9f || state == MoveState.Idle)
        {
            PrepareRun();
        }
        else
        {
            PrepareIdle();
        }
    }

    void PrepareIdle()
    {
        state = MoveState.Idle;
        stateTimer = random.Range(0.6f, 1.4f);
    }

    void PrepareRun()
    {
        state = MoveState.Running;
        stateTimer = random.Range(1.0f, 2.5f);
        runTarget = RandomRunPoint();
    }

    // Chooses an anchor in front of him and jumps to the start of the swing.
    void PrepareSwingStart()
    {
        anchor = ChooseAnchor();

        MyVector3 offset = anchor - position;
        float heading = MyMath.Atan2(offset.x, offset.z) + random.Range(-0.3f, 0.3f);
        swingDirection = new MyVector3(MyMath.Sin(heading), 0.0f, MyMath.Cos(heading));
        swingAngle = -random.Range(minEntryAngle, maxEntryAngle);

        state = MoveState.SwingStart;
        moveStart = position;
        moveEnd = GetSwingPosition();
        moveProgress = 0.0f;
        facing = swingDirection;
    }

    MyVector3 ChooseAnchor()
    {
        int first = random.Index(anchors.Count);
        MyVector3 farthest = position;
        float farthestDistance = -1.0f;

        for (int index = 0; index < anchors.Count; index++)
        {
            MyVector3 candidate = UnityBridge.ToMyVector3(anchors[(first + index) % anchors.Count].position);
            float distance = MyVector3.Distance(new MyVector3(candidate.x, position.y, candidate.z), position);

            if (distance > ropeLength * MyMath.Sin(maxEntryAngle))
            {
                return candidate;
            }
            if (distance > farthestDistance)
            {
                farthest = candidate;
                farthestDistance = distance;
            }
        }

        return farthest;
    }

    // Lets go of the web and lands in front of him, inside the roof area.
    void PrepareSwingEnd()
    {
        state = MoveState.SwingEnd;
        nextState = random.Value() < 0.7f ? MoveState.Running : MoveState.Idle;
        moveStart = position;
        moveEnd = position + facing * landingDistance;
        moveEnd.x = MyMath.Clamp(moveEnd.x, runAreaMin.x, runAreaMax.x);
        moveEnd.z = MyMath.Clamp(moveEnd.z, runAreaMin.z, runAreaMax.z);

        // Near the edge of the area he drops almost straight down, without turning around.
        MyVector3 way = new MyVector3(moveEnd.x - moveStart.x, 0.0f, moveEnd.z - moveStart.z);
        if (way.Magnitude() > 1.0f)
        {
            facing = way.Normalize();
        }

        moveEnd.y = crouchHeight;
        moveProgress = 0.0f;
    }

    MyVector3 RandomRunPoint()
    {
        float x = random.Range(runAreaMin.x, runAreaMax.x);
        float z = random.Range(runAreaMin.z, runAreaMax.z);
        return new MyVector3(x, groundHeight, z);
    }

    // Keeps the last direction if the movement is only vertical.
    MyVector3 GetFlatDirection(MyVector3 direction)
    {
        MyVector3 flat = new MyVector3(direction.x, 0.0f, direction.z);
        return flat.SqrMagnitude() > 1e-4f ? flat.Normalize() : facing;
    }

    void StepIdle(float dt)
    {
        StandUp(dt);

        stateTimer -= dt;
        if (stateTimer <= 0.0f)
        {
            ChooseNextMove();
        }
    }

    void StepRun(float dt)
    {
        StandUp(dt);

        MyVector3 offset = new MyVector3(runTarget.x - position.x, 0.0f, runTarget.z - position.z);
        float distance = offset.Magnitude();
        float stepLength = runSpeed * dt;

        if (distance <= stepLength)
        {
            runTarget = RandomRunPoint();
        }
        else
        {
            position = position + offset * (stepLength / distance);
            facing = GetFlatDirection(offset);
        }

        stateTimer -= dt;
        if (stateTimer <= 0.0f)
        {
            ChooseNextMove();
        }
    }

    // SwingEnd finishes crouched.
    void StandUp(float dt)
    {
        position.y += (groundHeight - position.y) * MyMath.Clamp01(8.0f * dt);
    }

    void StepSwingStart(float dt)
    {
        moveProgress = MyMath.Min(moveProgress + dt / swingStartTime, 1.0f);
        position = FollowClip(swingStartHeight, swingStartForward, takeOff, 1.0f);

        if (moveProgress >= 1.0f)
        {
            MyVector3 tangent = swingDirection * MyMath.Cos(swingAngle) + MyVector3.Up() * MyMath.Sin(swingAngle);
            swingVelocity = MyMath.Clamp(MyVector3.Dot(velocity, tangent) / ropeLength, 0.0f, 0.6f);
            stateTimer = random.Range(1.0f, 4.0f);
            state = MoveState.Swinging;
        }
    }

    void StepSwingEnd(float dt)
    {
        moveProgress = MyMath.Min(moveProgress + dt / swingEndTime, 1.0f);
        position = FollowClip(swingEndHeight, swingEndForward, 0.0f, landing);

        if (moveProgress >= 1.0f)
        {
            if (nextState == MoveState.Running)
            {
                PrepareRun();
            }
            else
            {
                PrepareIdle();
            }
        }
    }

    // His height follows the vertical movement of the clip. The difference with the real end height
    // is added little by little while he is in the air (between warpStart and warpEnd).
    MyVector3 FollowClip(float[] height, float[] forward, float warpStart, float warpEnd)
    {
        float clipHeight = Sample(height, moveProgress);
        float missing = moveEnd.y - moveStart.y - Sample(height, 1.0f);
        float warp = MyMath.SmoothStep((moveProgress - warpStart) / (warpEnd - warpStart));

        MyVector3 result = MyVector3.Lerp(moveStart, moveEnd, Sample(forward, moveProgress));
        result.y = moveStart.y + clipHeight + missing * warp;
        return result;
    }

    float Sample(float[] curve, float t)
    {
        float place = MyMath.Clamp01(t) * (curve.Length - 1);
        int index = MyMath.Floor(place);

        if (index >= curve.Length - 1)
        {
            return curve[curve.Length - 1];
        }

        return MyMath.Lerp(curve[index], curve[index + 1], place - index);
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

        // He lets go when he is moving forward and up.
        stateTimer -= dt;
        if (stateTimer <= 0.0f && swingVelocity > 0.0f && swingAngle > 0.0f)
        {
            PrepareSwingEnd();
        }
    }

    void StepCaught(float dt)
    {
        MyVector3 offset = holdPoint - center;
        center = center + offset.Normalize() * MyMath.Min(pullSpeed * dt, offset.Magnitude());

        float shake = time * struggleSpeed;
        position = drOctopus.ToWorldPoint(center) + new MyVector3(MyMath.Sin(shake), MyMath.Sin(shake * 1.3f), 0.0f) * struggleAmplitude;
    }

    // Looks where he moves. While swinging he also leans so the web goes over his head.
    void UpdateRotation(float dt)
    {
        MyQuaternion target = new MyQuaternion(MyVector3.Up(), MyMath.Atan2(facing.x, facing.z));

        if (state == MoveState.Caught)
        {
            float heading = drOctopus.GetHeading() + MyMath.PI;
            target = new MyQuaternion(MyVector3.Up(), heading);
            facing = new MyVector3(MyMath.Sin(heading), 0.0f, MyMath.Cos(heading));
        }
        else if (state == MoveState.Swinging)
        {
            target = MyQuaternion.Multiply(target, new MyQuaternion(MyVector3.Right(), -swingAngle));
        }

        if (MyQuaternion.ScalarProduct(rotation, target) < 0.0f)
        {
            target = MyQuaternion.ProductByScalar(target, -1.0f);
        }

        rotation = Interpolation.SLERP(rotation, target, MyMath.Clamp01(turnSpeed * dt)).Normalize();
    }

    void UpdateAnimator()
    {
        if (animator == null)
        {
            return;
        }

        bool runsNext = state == MoveState.SwingEnd && nextState == MoveState.Running;
        float swingSpeed = state == MoveState.SwingEnd ? swingEndLength / swingEndTime : swingStartLength / swingStartTime;

        animator.SetBool("Running", state == MoveState.Running || runsNext);
        animator.SetBool("Swinging", state == MoveState.SwingStart || state == MoveState.Swinging);
        animator.SetBool("Caught", state == MoveState.Caught);
        animator.SetFloat("SwingSpeed", swingSpeed);
        animator.SetFloat("RunSpeed", runSpeed / runClipSpeed);
    }

    // On the ground the feet stay on the roof. In the air the hips stay in his simulated position.
    void UpdateModel()
    {
        if (model == null)
        {
            return;
        }

        MyVector3 grounded = new MyVector3(position.x, 0.0f, position.z);
        MyVector3 pinned = UnityBridge.ToMyVector3(model.position) + position - UnityBridge.ToMyVector3(hips.position);
        model.position = UnityBridge.ToUnity(MyVector3.Lerp(grounded, pinned, MyMath.SmoothStep(airAmount)));
    }

    // The web comes out of his hand in SwingStart and holds him while he swings.
    void UpdateWeb()
    {
        bool shooting = state == MoveState.SwingStart && moveProgress > webShot;
        webLine.enabled = shooting || state == MoveState.Swinging;

        if (webLine.enabled)
        {
            float shot = shooting ? MyMath.Clamp01((moveProgress - webShot) / 0.12f) : 1.0f;
            MyVector3 hand = UnityBridge.ToMyVector3(webHand.position);
            webLine.SetPosition(0, UnityBridge.ToUnity(MyVector3.Lerp(hand, anchor, shot)));
            webLine.SetPosition(1, UnityBridge.ToUnity(hand));
        }
    }
}
