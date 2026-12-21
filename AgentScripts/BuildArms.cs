using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildArms
{
    const string MATERIALS_FOLDER = "Assets/Materials";
    const float SEGMENT_LENGTH = 0.85f;
    const int SEGMENTS = 7;
    const int FINGERS = 3;

    static Transform armsRoot;
    static DrOctopus drOctopus;

    public static string All()
    {
        armsRoot = CreateRoot("Arms").transform;
        drOctopus = GameObject.Find("DrOctopus").GetComponent<DrOctopus>();

        BuildArm("Arm_UpperLeft", 0, new Vector3(-0.25f, 1.75f, -0.35f), new Vector3(-0.6f, 0.8f, -0.2f));
        BuildArm("Arm_UpperRight", 1, new Vector3(0.25f, 1.75f, -0.35f), new Vector3(0.6f, 0.8f, -0.2f));
        drOctopus.leftArm = BuildArm("Arm_LowerLeft", 2, new Vector3(-0.25f, 1.35f, -0.35f), new Vector3(-1.0f, 0.25f, -0.2f));
        drOctopus.rightArm = BuildArm("Arm_LowerRight", 3, new Vector3(0.25f, 1.35f, -0.35f), new Vector3(1.0f, 0.25f, -0.2f));

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "Arms built";
    }

    static MechanicalArm BuildArm(string name, int armIndex, Vector3 mount, Vector3 restDirection)
    {
        Vector3 d = restDirection.normalized;

        GameObject arm = new GameObject(name);
        arm.transform.SetParent(armsRoot, false);
        arm.transform.localPosition = Vector3.zero;
        arm.transform.localRotation = Quaternion.identity;

        List<Transform> joints = new List<Transform>();
        for (int index = 0; index <= SEGMENTS; index++)
        {
            GameObject joint = new GameObject("Joint_" + index);
            joint.transform.SetParent(arm.transform, false);
            joint.transform.position = mount + d * SEGMENT_LENGTH * index;
            joint.transform.rotation = Quaternion.identity;
            joints.Add(joint.transform);
        }

        for (int index = 0; index < SEGMENTS; index++)
        {
            CreatePart(PrimitiveType.Sphere, "Ball", joints[index], Vector3.zero, Vector3.zero, Vector3.one * 0.2f, "M_Joint");
            for (int k = 0; k < 4; k++)
            {
                GameObject ring = CreatePart(PrimitiveType.Cylinder, "Ring_" + k, joints[index], d * SEGMENT_LENGTH * (k + 0.5f) / 4.0f, Vector3.zero, new Vector3(0.14f, 0.09f, 0.14f), "M_Metal");
                ring.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d);
            }
        }

        CreatePart(PrimitiveType.Sphere, "Palm", joints[SEGMENTS], Vector3.zero, Vector3.zero, Vector3.one * 0.24f, "M_Metal");
        ClawController claw = BuildClaw(joints[SEGMENTS], d);

        MechanicalArm mechanicalArm = arm.AddComponent<MechanicalArm>();
        mechanicalArm.armIndex = armIndex;
        mechanicalArm.joints = joints;
        mechanicalArm.claw = claw;
        mechanicalArm.spiderMan = GameObject.Find("SpiderMan").GetComponent<SpiderMan>();
        mechanicalArm.drOctopus = drOctopus;
        return mechanicalArm;
    }

    static ClawController BuildClaw(Transform parent, Vector3 d)
    {
        Vector3 u = Vector3.Cross(d, Vector3.forward).normalized;
        Vector3 v = Vector3.Cross(u, d).normalized;
        ClawController claw = parent.gameObject.AddComponent<ClawController>();

        for (int f = 0; f < FINGERS; f++)
        {
            float angle = f * 120.0f * Mathf.Deg2Rad;
            Vector3 r = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);

            GameObject finger = new GameObject("Finger_" + f);
            finger.transform.SetParent(parent, false);
            finger.transform.localPosition = d * 0.04f + r * 0.12f;
            finger.transform.localRotation = Quaternion.identity;

            Vector3 lower = d * Mathf.Cos(0.5f) + r * Mathf.Sin(0.5f);
            Vector3 upper = d * Mathf.Cos(0.6f) - r * Mathf.Sin(0.6f);

            GameObject lowerPhalanx = CreatePart(PrimitiveType.Cube, "LowerPhalanx", finger.transform, lower * 0.125f, Vector3.zero, new Vector3(0.06f, 0.06f, 0.25f), "M_Metal");
            lowerPhalanx.transform.localRotation = Quaternion.LookRotation(lower, r);
            GameObject upperPhalanx = CreatePart(PrimitiveType.Cube, "UpperPhalanx", finger.transform, lower * 0.25f + upper * 0.125f, Vector3.zero, new Vector3(0.05f, 0.05f, 0.25f), "M_Joint");
            upperPhalanx.transform.localRotation = Quaternion.LookRotation(upper, r);

            Vector3 axis = Vector3.Cross(d, r).normalized;
            claw.fingers.Add(finger.transform);
            claw.fingerAxes.Add(new MyVector3(axis.x, axis.y, axis.z));
        }

        return claw;
    }

    static GameObject CreateRoot(string name)
    {
        foreach (GameObject old in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (old.name == name)
            {
                Object.DestroyImmediate(old);
            }
        }

        GameObject root = new GameObject(name);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        return root;
    }

    static GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 euler, Vector3 scale, string material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = Quaternion.Euler(euler);
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS_FOLDER + "/" + material + ".mat");
        return part;
    }
}
