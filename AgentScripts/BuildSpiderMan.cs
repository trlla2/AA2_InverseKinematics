using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildSpiderMan
{
    const string MATERIALS_FOLDER = "Assets/Materials";

    public static string All()
    {
        GameObject root = CreateRoot("SpiderMan");
        root.transform.position = new Vector3(0.0f, 0.9f, 4.0f);
        Transform parent = root.transform;

        CreatePart(PrimitiveType.Capsule, "Torso", parent, new Vector3(0.0f, 0.1f, 0.0f), Vector3.zero, new Vector3(0.4f, 0.38f, 0.3f), "M_SpiderRed");
        CreatePart(PrimitiveType.Sphere, "Head", parent, new Vector3(0.0f, 0.62f, 0.0f), Vector3.zero, new Vector3(0.3f, 0.34f, 0.3f), "M_SpiderRed");
        CreatePart(PrimitiveType.Cube, "LegLeft", parent, new Vector3(-0.1f, -0.52f, 0.0f), Vector3.zero, new Vector3(0.15f, 0.76f, 0.16f), "M_SpiderBlue");
        CreatePart(PrimitiveType.Cube, "LegRight", parent, new Vector3(0.1f, -0.52f, 0.0f), Vector3.zero, new Vector3(0.15f, 0.76f, 0.16f), "M_SpiderBlue");
        CreatePart(PrimitiveType.Cube, "ArmLeft", parent, new Vector3(-0.27f, 0.15f, 0.0f), Vector3.zero, new Vector3(0.1f, 0.5f, 0.1f), "M_SpiderBlue");
        CreatePart(PrimitiveType.Cube, "ArmRight", parent, new Vector3(0.17f, 0.62f, 0.0f), Vector3.zero, new Vector3(0.1f, 0.6f, 0.1f), "M_SpiderBlue");

        GameObject web = new GameObject("WebLine");
        web.transform.SetParent(parent, false);
        LineRenderer webLine = web.AddComponent<LineRenderer>();
        webLine.positionCount = 2;
        webLine.useWorldSpace = true;
        webLine.startWidth = 0.03f;
        webLine.endWidth = 0.03f;
        webLine.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS_FOLDER + "/M_Web.mat");
        webLine.enabled = false;

        SpiderMan spiderMan = root.AddComponent<SpiderMan>();
        spiderMan.webLine = webLine;
        spiderMan.drOctopus = GameObject.Find("DrOctopus").GetComponent<DrOctopus>();
        Transform environment = GameObject.Find("Environment").transform;
        spiderMan.anchors = new List<Transform>
        {
            environment.Find("Anchor_0"),
            environment.Find("Anchor_1"),
            environment.Find("Anchor_2")
        };

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "SpiderMan built";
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
