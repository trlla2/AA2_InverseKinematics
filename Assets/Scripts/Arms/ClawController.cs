using System.Collections.Generic;
using UnityEngine;

public class ClawController : MonoBehaviour
{
    public List<Transform> fingers = new List<Transform>();
    public List<MyVector3> fingerAxes = new List<MyVector3>();
    public float openAngle = 0.7f;
    public float closedAngle = 0.0f;
    public float closeTime = 0.35f;

    private float amount = 0.0f;
    private float targetAmount = 0.0f;

    public void Close()
    {
        targetAmount = 1.0f;
    }

    public void Open()
    {
        targetAmount = 0.0f;
    }

    public bool IsClosed()
    {
        return amount >= 1.0f;
    }

    public void StepSimulation(float dt)
    {
        float change = dt / closeTime;
        amount += MyMath.Clamp(targetAmount - amount, -change, change);

        for (int index = 0; index < fingers.Count; index++)
        {
            MyQuaternion open = new MyQuaternion(fingerAxes[index], openAngle);
            MyQuaternion closed = new MyQuaternion(fingerAxes[index], closedAngle);
            fingers[index].localRotation = UnityBridge.ToUnity(Interpolation.SLERP(open, closed, MyMath.SmoothStep(amount)));
        }
    }
}
