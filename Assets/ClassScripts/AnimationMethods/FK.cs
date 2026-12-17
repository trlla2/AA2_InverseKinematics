using System.Collections.Generic;
using UnityEngine;

public static class FK
{
    public static void ApplyFK(
        List<Transform> joints,
        MyVector3 axis,
        float angle,
        int joint = 0 // index del pivote
        )
    {

        MyVector3 pivot = UnityBridge.ToMyVector3(joints[joint].position);

        for (int index = joint + 1; index < joints.Count; index++) {

            MyVector3 pseudoLink = UnityBridge.ToMyVector3(joints[index].position) - pivot;
            MyVector3 newPseudoLink = Rotation3D.QuaternionRot(pseudoLink, angle, axis);

            joints[index].position = UnityBridge.ToUnity(pivot + newPseudoLink);                  

        }   
    
    }

    // Absolute FK from the rest pose: incremental ApplyFK rotates around fixed world axes and accumulates error.
    public static void ComputeFK(
        MyVector3 basePosition,
        List<MyVector3> restLinks,
        List<MyVector3> localAxes,
        List<float> angles,
        List<MyVector3> outPositions,
        List<MyQuaternion> outRotations
        )
    {
        outPositions.Clear();
        outRotations.Clear();

        MyQuaternion q = MyQuaternion.IdentityQuaternion();
        MyVector3 p = basePosition;
        outPositions.Add(p);

        for (int index = 0; index < restLinks.Count; index++) {

            q = MyQuaternion.Multiply(q, new MyQuaternion(localAxes[index], angles[index]));
            p = p + Rotation3D.QuaternionRot(restLinks[index], q);

            outRotations.Add(q);
            outPositions.Add(p);
        }
    }

    public static void ApplyFK(
        List<Transform> joints,
        List<MyVector3> positions,
        List<MyQuaternion> rotations
        )
    {
        for (int index = 0; index < joints.Count; index++) {

            joints[index].position = UnityBridge.ToUnity(positions[index]);

            int rotationIndex = index < rotations.Count ? index : rotations.Count - 1;
            joints[index].rotation = UnityBridge.ToUnity(rotations[rotationIndex]);
        }
    }

}
