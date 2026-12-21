using System.Collections.Generic;
using UnityEngine;

public class MechanicalArm : MonoBehaviour
{
    public List<Transform> joints = new List<Transform>();
    public Transform target;
    public int armIndex = 0;
    public float maxBend = 1.5f;
    public float[] homeAngles = { -0.35f, 0.0f, 0.75f, 0.0f, 0.85f, 0.0f, 0.75f };

    private MyVector3 basePosition;
    private Gradient gradient;
    private List<Hinge2d> limits = new List<Hinge2d>();
    private List<MyVector3> restLinks = new List<MyVector3>();
    private List<MyVector3> localAxes = new List<MyVector3>();
    private List<float> currentAngles = new List<float>();
    private List<MyVector3> positions = new List<MyVector3>();
    private List<MyQuaternion> rotations = new List<MyQuaternion>();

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
        gradient = new Gradient(basePosition, restLinks, localAxes, limits);
        RefreshPose();
    }

    public void StepSimulation(float dt)
    {
        gradient.Solve(currentAngles, UnityBridge.ToMyVector3(target.position));
        RefreshPose();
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
            limits.Add(new Hinge2d(maxBend, -maxBend));
        }
    }

    void RefreshPose()
    {
        FK.ComputeFK(basePosition, restLinks, localAxes, currentAngles, positions, rotations);
        FK.ApplyFK(joints, positions, rotations);
    }
}
