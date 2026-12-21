using System.Collections.Generic;

public class Gradient
{
    public float alpha = 0.006f;
    public float step = 0.001f;
    public float tolerance = 0.0004f;
    public int maxIterations = 12;
    public float comfortWeight = 0.02f;
    public float aimWeight = 0.0f;

    private MyVector3 basePosition;
    private MyVector3 target;
    private MyVector3 aimPoint;
    private List<MyVector3> restLinks;
    private List<MyVector3> localAxes;
    private List<Hinge2d> limits;
    private List<float> homeAngles;
    private List<float> gradient = new List<float>();
    private List<MyVector3> positions = new List<MyVector3>();
    private List<MyQuaternion> rotations = new List<MyQuaternion>();

    public Gradient(MyVector3 basePosition, List<MyVector3> restLinks, List<MyVector3> localAxes, List<Hinge2d> limits, List<float> homeAngles)
    {
        this.basePosition = basePosition;
        this.restLinks = restLinks;
        this.localAxes = localAxes;
        this.limits = limits;
        this.homeAngles = homeAngles;
    }

    public void Solve(List<float> theta, MyVector3 target, MyVector3 aimPoint)
    {
        this.target = target;
        this.aimPoint = aimPoint;

        for (int iteration = 0; iteration < maxIterations; iteration++)
        {
            if (aimWeight == 0.0f && (GetEndEffectorPosition(theta) - target).SqrMagnitude() < tolerance)
            {
                return;
            }

            CalculateGradient(theta);

            for (int index = 0; index < theta.Count; index++)
            {
                theta[index] = limits[index].AngleConstraint(theta[index] - alpha * gradient[index]);
            }
        }
    }

    public MyVector3 GetEndEffectorPosition(List<float> theta)
    {
        FK.ComputeFK(basePosition, restLinks, localAxes, theta, positions, rotations);
        return positions[positions.Count - 1];
    }

    float Cost(List<float> theta)
    {
        MyVector3 endEffector = GetEndEffectorPosition(theta);
        float cost = (endEffector - target).SqrMagnitude();

        for (int index = 0; index < theta.Count; index++)
        {
            float offset = theta[index] - homeAngles[index];
            cost += comfortWeight * offset * offset;
        }

        if (aimWeight > 0.0f)
        {
            MyVector3 clawDirection = (endEffector - positions[positions.Count - 2]).Normalize();
            MyVector3 aimDirection = (aimPoint - target).Normalize();
            cost += aimWeight * (1.0f - MyVector3.Dot(clawDirection, aimDirection));
        }

        return cost;
    }

    void CalculateGradient(List<float> theta)
    {
        gradient.Clear();
        float cost = Cost(theta);

        for (int index = 0; index < theta.Count; index++)
        {
            float angle = theta[index];
            theta[index] = angle + step;
            gradient.Add((Cost(theta) - cost) / step);
            theta[index] = angle;
        }
    }
}
