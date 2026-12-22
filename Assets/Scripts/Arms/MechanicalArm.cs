using System.Collections.Generic;
using UnityEngine;

public class MechanicalArm : MonoBehaviour
{
    public enum ArmState { Following, Chasing, Grabbing, Holding, Retracting, Walking }

    public List<Transform> joints = new List<Transform>();
    public ClawController claw;
    public SpiderMan spiderMan;
    public DrOctopus drOctopus;
    public int armIndex = 0;
    public float maxBend = 1.5f;
    public float baseBackBend = 0.5f; // how much the first joint can lean back
    public float backBend = 0.15f; // how much the other joints can bend back
    public float upBend = 0.9f;
    public float downBend = 0.5f;
    public float[] homeAngles = { -0.35f, 0.0f, 0.75f, 0.0f, 0.85f, 0.0f, 0.75f };
    public float jointSmoothing = 7.0f;
    public float holdSmoothing = 25.0f;
    public float smoothingChange = 20.0f;
    public float maxJointSpeed = 2.0f;
    public float targetSpeed = 4.0f;
    public float followSpeed = 9.0f; // target speed when it follows the mouse
    public float followForward = 0.7f; // the mouse point stays this far in front of him
    public float maxReach = 5.0f;
    public MyVector3 followSpread = new MyVector3(0.45f, 0.3f, 0.0f); // keeps the claws apart
    public float grabDistance = 0.25f;
    public float holdBreakDistance = 0.8f;
    public float retractTime = 2.5f;
    public float swayAmplitude = 0.25f;
    public float swaySpeed = 1.2f;
    public float aimWeight = 0.1f;
    public float avoidWeight = 0.5f;
    public float floorHeight = 0.35f;
    public float backLimit = 0.9f;
    public float bodyRadius = 0.6f;
    public float bodyHeight = 2.0f;
    public float legSmoothing = 40.0f;
    public float legJointSpeed = 9.0f;
    public float legPoseWeight = 0.02f;
    public float legAimWeight = 3.0f;
    public float legRange = 0.8f; // joint limits around the leg pose
    public int legIterations = 40;
    public float legMaxBend = 2.0f;
    public float[] legStartAngles = { 0.0f, 0.6f, 0.0f, -1.0f, 0.0f, -1.2f, 0.0f };
    public float legStuckDistance = 0.4f;
    public bool showGizmos = true;

    private MyVector3 basePosition;
    private Gradient gradient;
    private List<Hinge2d> limits = new List<Hinge2d>();
    private List<MyVector3> restLinks = new List<MyVector3>();
    private List<MyVector3> localAxes = new List<MyVector3>();
    private List<float> currentAngles = new List<float>();
    private List<MyVector3> positions = new List<MyVector3>();
    private List<MyQuaternion> rotations = new List<MyQuaternion>();
    private List<MyVector3> worldPositions = new List<MyVector3>();
    private List<MyQuaternion> worldRotations = new List<MyQuaternion>();
    private ArmState state = ArmState.Retracting;
    private float retractTimer = 0.0f;
    private float time = 0.0f;
    private float currentSmoothing = 0.0f;
    private float armComfortWeight = 0.0f;
    private int armIterations = 0;
    private MyVector3 homeTip;
    private MyVector3 currentTarget; // in Dr. Octopus space
    private MyVector3 aimPoint; // under the mouse
    private bool aimsSpiderMan = false;
    private List<float> armHome = new List<float>();
    private List<float> legHome = new List<float>();
    private List<float> home = new List<float>(); // rest pose in use: arm or leg
    private List<float> solvedAngles = new List<float>();

    public void Initialize()
    {
        if (restLinks.Count == 0)
        {
            BuildChain();
        }
        UseArmPose();
        ResetAngles();
        gradient = new Gradient(basePosition, restLinks, localAxes, limits, home);
        gradient.floorAt = GetFloor;
        homeTip = gradient.GetEndEffectorPosition(home);
        armComfortWeight = gradient.comfortWeight;
        armIterations = gradient.maxIterations;
        currentTarget = homeTip;
        currentSmoothing = jointSmoothing;
        StopWalking();
        RefreshPose();
    }

    public void StepSimulation(float dt)
    {
        time += dt;
        UpdateState(dt);
        MoveTarget(dt);
        SolveAngles();
        SmoothAngles(dt);
        RefreshPose();
        claw.StepSimulation(dt);
    }

    // Lets Spider-Man go. An arm that works as a leg keeps walking.
    public void Release()
    {
        if (state != ArmState.Walking)
        {
            StopWalking();
        }
    }

    public void StopWalking()
    {
        UseArmPose();
        state = ArmState.Retracting;
        retractTimer = retractTime;
        claw.Open();
    }

    // foot is its rest position in Dr. Octopus space.
    public void StartWalking(MyVector3 foot)
    {
        if (legHome.Count == 0)
        {
            FindLegPose(foot);
        }

        UseLegPose();
        state = ArmState.Walking;
        SetFootTarget(GetTipPosition());
        RestartSolver();
        claw.Open();
    }

    // point is the mouse position in the world. If onSpiderMan is true the arm goes for him.
    public void SetAim(MyVector3 point, bool onSpiderMan)
    {
        aimPoint = point;
        aimsSpiderMan = onSpiderMan;
    }

    public void SetFootTarget(MyVector3 position)
    {
        currentTarget = drOctopus.ToLocalPoint(position);
    }

    public ArmState GetState()
    {
        return state;
    }

    public MyVector3 GetTipPosition()
    {
        return worldPositions[worldPositions.Count - 1];
    }

    void BuildChain()
    {
        basePosition = drOctopus.ToLocalPoint(UnityBridge.ToMyVector3(joints[0].position));

        for (int index = 0; index < joints.Count - 1; index++)
        {
            MyVector3 link = UnityBridge.ToMyVector3(joints[index + 1].position) - UnityBridge.ToMyVector3(joints[index].position);
            restLinks.Add(drOctopus.ToLocalDirection(link));
        }

        MyVector3 direction = restLinks[0].Normalize();
        MyVector3 bendAxis = MyVector3.Cross(direction, MyVector3.Forward()).Normalize();
        MyVector3 sideAxis = MyVector3.Cross(bendAxis, direction).Normalize();

        // Mirrored, so a positive angle bends forward or up in the four arms.
        if (direction.x < 0.0f)
        {
            sideAxis = -sideAxis;
        }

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
            armHome.Add(homeAngles[index]);
            home.Add(homeAngles[index]);
            solvedAngles.Add(homeAngles[index]);
            limits.Add(new Hinge2d(maxBend, -maxBend));
        }
    }

    void UseArmPose()
    {
        for (int index = 0; index < home.Count; index++)
        {
            bool bendsForward = index % 2 == 0;
            float back = index == 0 ? baseBackBend : backBend;

            home[index] = armHome[index];
            limits[index].minAngle = bendsForward ? -back : -downBend;
            limits[index].maxAngle = bendsForward ? maxBend : upBend;
        }
    }

    void UseLegPose()
    {
        for (int index = 0; index < home.Count; index++)
        {
            home[index] = legHome[index];
            limits[index].minAngle = legHome[index] - legRange;
            limits[index].maxAngle = legHome[index] + legRange;
        }
    }

    // Finds once the leg pose: the foot in its place and the claw pointing straight down.
    void FindLegPose(MyVector3 foot)
    {
        for (int index = 0; index < home.Count; index++)
        {
            legHome.Add(0.0f);
        }

        UseLegPose();
        for (int index = 0; index < home.Count; index++)
        {
            limits[index].minAngle = -legMaxBend;
            limits[index].maxAngle = legMaxBend;
            legHome[index] = legStartAngles[index];
            home[index] = legStartAngles[index];
        }

        gradient.aimWeight = legAimWeight;
        gradient.avoidWeight = 0.0f;
        gradient.comfortWeight = legPoseWeight;
        gradient.maxIterations = 3000;
        gradient.Solve(legHome, foot, foot - MyVector3.Up());
    }

    void ResetAngles()
    {
        RestartSolver();
        for (int index = 0; index < home.Count; index++)
        {
            currentAngles[index] = home[index];
        }
    }

    void UpdateState(float dt)
    {
        float tipDistance = MyVector3.Distance(GetTipPosition(), spiderMan.GetGrabPoint(armIndex));

        if (state == ArmState.Following)
        {
            if (aimsSpiderMan)
            {
                state = ArmState.Chasing;
            }
        }
        else if (state == ArmState.Chasing)
        {
            if (!aimsSpiderMan)
            {
                state = ArmState.Following;
            }
            else if (tipDistance < grabDistance)
            {
                state = ArmState.Grabbing;
                claw.Close();
            }
        }
        else if (state == ArmState.Grabbing)
        {
            if (!aimsSpiderMan || tipDistance > grabDistance * 1.5f)
            {
                state = ArmState.Chasing;
                claw.Open();
            }
            else if (claw.IsClosed())
            {
                state = ArmState.Holding;
            }
        }
        else if (state == ArmState.Holding)
        {
            if (tipDistance > holdBreakDistance)
            {
                state = ArmState.Chasing;
                claw.Open();
            }
        }
        else if (state == ArmState.Retracting)
        {
            retractTimer -= dt;
            if (retractTimer <= 0.0f)
            {
                state = ArmState.Following;
            }
        }
    }

    MyVector3 GetTarget()
    {
        if (state == ArmState.Retracting)
        {
            float phase = time * swaySpeed + armIndex * MyMath.HALF_PI;
            MyVector3 sway = new MyVector3(MyMath.Sin(phase), MyMath.Cos(phase * 0.7f), MyMath.Sin(phase * 0.5f)) * swayAmplitude;
            return homeTip + sway;
        }

        MyVector3 target;
        if (state == ArmState.Following)
        {
            float side = basePosition.x < 0.0f ? -1.0f : 1.0f;
            float height = armIndex < 2 ? 1.0f : -1.0f;
            if (drOctopus.GetMode() != DrOctopus.BodyMode.Grounded)
            {
                height = 0.0f; // only the two upper arms are free
            }

            target = drOctopus.ToLocalPoint(aimPoint);
            target = target + new MyVector3(followSpread.x * side, followSpread.y * height, followSpread.z);
            target.z = MyMath.Max(target.z, followForward);
        }
        else
        {
            target = drOctopus.ToLocalPoint(spiderMan.GetGrabPoint(armIndex));
            target.z = MyMath.Max(target.z, 0.0f);
        }

        return ClampToReach(target);
    }

    // Lowest height for a point of the arm, in Dr. Octopus space: floorHeight over the ground below it.
    float GetFloor(MyVector3 point)
    {
        MyVector3 world = drOctopus.ToWorldPoint(point);
        return point.y + drOctopus.GetGroundHeight(world) + floorHeight - world.y;
    }

    // Closest point that the arm can reach without leaving its limits.
    MyVector3 ClampToReach(MyVector3 target)
    {
        MyVector3 offset = target - basePosition;
        target = basePosition + offset.Normalize() * MyMath.Min(offset.Magnitude(), maxReach);
        target.y = MyMath.Max(target.y, GetFloor(target));
        return target;
    }

    void MoveTarget(float dt)
    {
        if (state == ArmState.Walking)
        {
            return;
        }

        float speed = state == ArmState.Following ? followSpeed : targetSpeed;
        MyVector3 offset = GetTarget() - currentTarget;
        currentTarget = currentTarget + offset.Normalize() * MyMath.Min(speed * dt, offset.Magnitude());
    }

    // The chain is solved in Dr. Octopus space, so moving his body never changes the rest links.
    void SolveAngles()
    {
        bool walking = state == ArmState.Walking;
        MyVector3 clawAim = drOctopus.ToLocalPoint(spiderMan.GetPosition());
        if (state == ArmState.Following)
        {
            clawAim = currentTarget + currentTarget - basePosition;
        }
        else if (walking)
        {
            clawAim = currentTarget - drOctopus.ToLocalDirection(MyVector3.Up());
        }

        gradient.aimWeight = state == ArmState.Retracting ? 0.0f : aimWeight;
        if (walking)
        {
            gradient.aimWeight = legAimWeight;
        }

        gradient.avoidWeight = walking ? 0.0f : avoidWeight;
        gradient.minForward = -backLimit;
        gradient.bodyRadius = bodyRadius;
        gradient.bodyHeight = bodyHeight;
        gradient.comfortWeight = walking ? legPoseWeight : armComfortWeight;
        gradient.maxIterations = walking ? legIterations : armIterations;
        gradient.Solve(solvedAngles, currentTarget, clawAim);

        if (walking && MyVector3.Distance(gradient.GetEndEffectorPosition(solvedAngles), currentTarget) > legStuckDistance)
        {
            RestartSolver();
            gradient.Solve(solvedAngles, currentTarget, clawAim);
        }
    }

    // Starts again from the rest pose to leave a local minimum. The real joints still move smoothly.
    void RestartSolver()
    {
        for (int index = 0; index < home.Count; index++)
        {
            solvedAngles[index] = home[index];
        }
    }

    float GetTargetSmoothing()
    {
        if (state == ArmState.Walking)
        {
            return legSmoothing;
        }

        return state == ArmState.Holding ? holdSmoothing : jointSmoothing;
    }

    void SmoothAngles(float dt)
    {
        float change = smoothingChange * dt;
        currentSmoothing += MyMath.Clamp(GetTargetSmoothing() - currentSmoothing, -change, change);

        float t = MyMath.Clamp01(currentSmoothing * dt);
        float maxStep = (state == ArmState.Walking ? legJointSpeed : maxJointSpeed) * dt;

        for (int index = 0; index < currentAngles.Count; index++)
        {
            float delta = (solvedAngles[index] - currentAngles[index]) * t;
            currentAngles[index] += MyMath.Clamp(delta, -maxStep, maxStep);
        }
    }

    void RefreshPose()
    {
        FK.ComputeFK(basePosition, restLinks, localAxes, currentAngles, positions, rotations);

        worldPositions.Clear();
        worldRotations.Clear();
        for (int index = 0; index < positions.Count; index++)
        {
            worldPositions.Add(drOctopus.ToWorldPoint(positions[index]));
        }
        for (int index = 0; index < rotations.Count; index++)
        {
            worldRotations.Add(MyQuaternion.Multiply(drOctopus.GetRotation(), rotations[index]));
        }

        FK.ApplyFK(joints, worldPositions, worldRotations);
    }

    // Chain in the state color, solver target, error line, claw direction and detection range.
    void OnDrawGizmos()
    {
        if (!showGizmos || worldPositions.Count == 0)
        {
            return;
        }

        Color color = GetStateColor();
        MyVector3 tip = GetTipPosition();
        MyVector3 target = drOctopus.ToWorldPoint(currentTarget);
        MyVector3 clawDirection = (tip - worldPositions[worldPositions.Count - 2]).Normalize();

        for (int index = 0; index < worldPositions.Count - 1; index++)
        {
            MyGizmos.Line(worldPositions[index], worldPositions[index + 1], color);
            MyGizmos.WireSphere(worldPositions[index], 0.13f, color);
        }

        MyGizmos.Line(tip, tip + clawDirection * 0.6f, Color.white);
        MyGizmos.WireSphere(target, 0.12f, Color.magenta);
        MyGizmos.Line(tip, target, Color.magenta);

        if (state == ArmState.Chasing)
        {
            MyGizmos.Line(target, spiderMan.GetGrabPoint(armIndex), Color.yellow);
            MyGizmos.WireSphere(spiderMan.GetGrabPoint(armIndex), grabDistance, Color.yellow);
        }

        string error = MyVector3.Distance(tip, target).ToString("0.00");
        MyGizmos.Label(worldPositions[4] + MyVector3.Up() * 0.35f, name + "\n" + state + "  " + error + " m", color);
    }

    Color GetStateColor()
    {
        if (state == ArmState.Following)
        {
            return Color.green;
        }
        if (state == ArmState.Chasing)
        {
            return Color.yellow;
        }
        if (state == ArmState.Grabbing)
        {
            return new Color(1.0f, 0.5f, 0.0f);
        }
        if (state == ArmState.Holding)
        {
            return Color.red;
        }
        if (state == ArmState.Walking)
        {
            return Color.cyan;
        }

        return Color.gray;
    }
}
