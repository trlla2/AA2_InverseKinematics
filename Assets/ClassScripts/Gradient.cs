using UnityEngine;

public class Gradient : MonoBehaviour
{
    public Transform Joint0;
    public Transform Joint1;
    public Transform Joint2;
    public Transform endEffector;
    public Transform target;


    public float alpha = 0.1f;
    private float tolerance = 1f;
    private float costFunction;
    private MyVector3 gradient;
    private MyVector3 theta;


    private float l1;
    private float l2;
    private float l3;

    // Start is called before the first frame update
    void Start()
    {
        MyVector3 joint0Position = UnityBridge.ToMyVector3(Joint0.position);
        MyVector3 joint1Position = UnityBridge.ToMyVector3(Joint1.position);
        MyVector3 joint2Position = UnityBridge.ToMyVector3(Joint2.position);
        MyVector3 endEffectorPosition = UnityBridge.ToMyVector3(endEffector.position);

        l1 = MyVector3.Distance(joint0Position, joint1Position);
        l2 = MyVector3.Distance(joint1Position, joint2Position);
        l3 = MyVector3.Distance(joint2Position, endEffectorPosition);

        costFunction = (endEffectorPosition - UnityBridge.ToMyVector3(target.position)).SqrMagnitude();
        theta = MyVector3.Zero();
    }

    // Update is called once per frame
    void Update()
    {

        if (costFunction > tolerance)
        {

            gradient = CalculateGradient();
            theta = theta - alpha * gradient;
            endEffector.position = UnityBridge.ToUnity(GetEndEffectorPosition(theta));


            Joint1.position = UnityBridge.ToUnity(GetJoint1Position());
            Joint2.position = UnityBridge.ToUnity(GetJoint2Position());
        }

        costFunction = (UnityBridge.ToMyVector3(endEffector.position) - UnityBridge.ToMyVector3(target.position)).SqrMagnitude();
    }


    float Cost(MyVector3 theta) {

        MyVector3 endEffector = GetEndEffectorPosition(theta);

        return (endEffector - UnityBridge.ToMyVector3(target.position)).SqrMagnitude();

    }

    MyVector3 CalculateGradient()
    {

        MyVector3 gradientVector;

        float step = 0.0001f;

        MyVector3 thetaXPlus = new MyVector3(theta.x + step, theta.y, theta.z);
        MyVector3 thetaYPlus = new MyVector3(theta.x, theta.y + step, theta.z);
        MyVector3 thetaZPlus = new MyVector3(theta.x, theta.y, theta.z + step);

        float DCostDX = (Cost(thetaXPlus) - Cost(theta)) / step;
        float DCostDY = (Cost(thetaYPlus) - Cost(theta)) / step;
        float DCostDZ = (Cost(thetaZPlus) - Cost(theta)) / step;


        gradientVector = new MyVector3(DCostDX, DCostDY, DCostDZ);

        return gradientVector;


    }


    MyVector3 GetEndEffectorPosition(MyVector3 theta)
    {
        MyVector3 joint0Position = UnityBridge.ToMyVector3(Joint0.position);

        float x = joint0Position.x + l1 * MyMath.Cos(theta.x)
                + l2 * MyMath.Cos(theta.x + theta.y)
                + l3 * MyMath.Cos(theta.x + theta.y + theta.z);
        float y = joint0Position.y + l1 * MyMath.Sin(theta.x)
                + l2 * MyMath.Sin(theta.x + theta.y)
                + l3 * MyMath.Sin(theta.x + theta.y + theta.z);

        return new MyVector3(x, y, 0.0f);
    }

    MyVector3 GetJoint2Position()
    {
        MyVector3 joint0Position = UnityBridge.ToMyVector3(Joint0.position);

        float x = joint0Position.x + l1 * MyMath.Cos(theta.x)
                + l2 * MyMath.Cos(theta.x + theta.y);
        float y = joint0Position.y + l1 * MyMath.Sin(theta.x)
                + l2 * MyMath.Sin(theta.x + theta.y);

        return new MyVector3(x, y, 0.0f);
    }

    MyVector3 GetJoint1Position()
    {
        MyVector3 joint0Position = UnityBridge.ToMyVector3(Joint0.position);

        float x = joint0Position.x + l1 * MyMath.Cos(theta.x);
        float y = joint0Position.y + l1 * MyMath.Sin(theta.x);

        return new MyVector3(x, y, 0.0f);
    }


}
