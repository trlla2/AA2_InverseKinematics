using System.Collections.Generic;
using UnityEngine;

public class MechanicalArm : MonoBehaviour
{
    public enum ArmState { Idle, Chasing }

    public List<Transform> joints = new List<Transform>();
    public SpiderMan spiderMan;
    public int armIndex = 0;
    public float maxBend = 1.5f;
    public float[] homeAngles = { -0.35f, 0.0f, 0.75f, 0.0f, 0.85f, 0.0f, 0.75f };
    public float jointSmoothing = 7.0f;
    public float maxJointSpeed = 2.0f;
    public float targetSpeed = 4.0f;
    public float detectionRange = 6.0f;
    public float swayAmplitude = 0.25f;
    public float swaySpeed = 1.2f;

    private MyVector3 basePosition;
    private Gradient gradient;
    private List<Hinge2d> limits = new List<Hinge2d>();
    private List<MyVector3> restLinks = new List<MyVector3>();
    private List<MyVector3> localAxes = new List<MyVector3>();
    private List<float> currentAngles = new List<float>();
    private List<MyVector3> positions = new List<MyVector3>();
    private List<MyQuaternion> rotations = new List<MyQuaternion>();
    private ArmState state = ArmState.Idle;
    private float time = 0.0f;
    private MyVector3 homeTip;
    private MyVector3 currentTarget;
    private List<float> home = new List<float>();
    private List<float> solvedAngles = new List<float>();

    void Start()
    {
        Initialize();
    }

    void Update()
    {
        StepSimulation(MyMath.Min(Time.deltaTime, 0.033f));
    }

    public void Initialize()
    {
        BuildChain();
        gradient = new Gradient(basePosition, restLinks, localAxes, limits, home);
        homeTip = gradient.GetEndEffectorPosition(home);
        currentTarget = homeTip;
        RefreshPose();
    }

    public void StepSimulation(float dt)
    {
        time += dt;
        UpdateState();
        MoveTarget(dt);
        gradient.Solve(solvedAngles, currentTarget);
        SmoothAngles(dt);
        RefreshPose();
    }

    public ArmState GetState()
    {
        return state;
    }

    public MyVector3 GetTipPosition()
    {
        return positions[positions.Count - 1];
    }

    void BuildChain()
    {
        basePosition = UnityBridge.ToMyVector3(joints[0].position);

        for (int index = 0; index < joints.Count - 1; index++)
        {
            restLinks.Add(UnityBridge.ToMyVector3(joints[index + 1].position) - UnityBridge.ToMyVector3(joints[index].position));
        }

        MyVector3 direction = restLinks[0].Normalize();
        MyVector3 bendAxis = MyVector3.Cross(direction, MyVector3.Forward()).Normalize();
        MyVector3 sideAxis = MyVector3.Cross(bendAxis, direction).Normalize();

        for (int index = 0; index < restLinks.Count; index++)
        {
            if (index % 2 == 0)
            {
                localAxes.Add(bendAxis);
            }
            else
            {
                localAxes.Add(sideAxis);
            }
            currentAngles.Add(homeAngles[index]);
            home.Add(homeAngles[index]);
            solvedAngles.Add(homeAngles[index]);
            limits.Add(new Hinge2d(maxBend, -maxBend));
        }
    }

    void UpdateState()
    {
        float baseDistance = MyVector3.Distance(basePosition, spiderMan.GetPosition());

        if (state == ArmState.Idle && baseDistance < detectionRange)
        {
            state = ArmState.Chasing;
        }
        else if (state == ArmState.Chasing && baseDistance > detectionRange * 1.1f)
        {
            state = ArmState.Idle;
        }
    }

    MyVector3 GetTarget()
    {
        if (state == ArmState.Idle)
        {
            float phase = time * swaySpeed + armIndex * MyMath.HALF_PI;
            return homeTip + new MyVector3(MyMath.Sin(phase), MyMath.Cos(phase * 0.7f), MyMath.Sin(phase * 0.5f)) * swayAmplitude;
        }

        return spiderMan.GetPosition();
    }

    void MoveTarget(float dt)
    {
        MyVector3 offset = GetTarget() - currentTarget;
        currentTarget = currentTarget + offset.Normalize() * MyMath.Min(targetSpeed * dt, offset.Magnitude());
    }

    void SmoothAngles(float dt)
    {
        float t = MyMath.Clamp01(jointSmoothing * dt);
        float maxStep = maxJointSpeed * dt;

        for (int index = 0; index < currentAngles.Count; index++)
        {
            float delta = (solvedAngles[index] - currentAngles[index]) * t;
            currentAngles[index] += MyMath.Clamp(delta, -maxStep, maxStep);
        }
    }

    void RefreshPose()
    {
        FK.ComputeFK(basePosition, restLinks, localAxes, currentAngles, positions, rotations);
        FK.ApplyFK(joints, positions, rotations);
    }
}
