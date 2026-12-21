using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildStage
{
    const string MATERIALS_FOLDER = "Assets/Materials";

    public static string All()
    {
        CreateMaterials();
        BuildEnvironment();
        BuildDrOctopus();
        SetupCameraAndLight();
        SetupDrOctopus();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "Stage built";
    }

    static void CreateMaterials()
    {
        if (!AssetDatabase.IsValidFolder(MATERIALS_FOLDER))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        CreateLitMaterial("M_Roof", new Color(0.30f, 0.31f, 0.34f), 0.0f, 0.2f);
        CreateLitMaterial("M_Concrete", new Color(0.45f, 0.45f, 0.48f), 0.0f, 0.2f);
        CreateLitMaterial("M_Steel", new Color(0.55f, 0.42f, 0.20f), 0.4f, 0.4f);
        CreateLitMaterial("M_Building", new Color(0.16f, 0.18f, 0.26f), 0.0f, 0.3f);
        CreateLitMaterial("M_Coat", new Color(0.20f, 0.36f, 0.22f), 0.0f, 0.3f);
        CreateLitMaterial("M_Skin", new Color(0.86f, 0.68f, 0.55f), 0.0f, 0.3f);
        CreateLitMaterial("M_Dark", new Color(0.10f, 0.10f, 0.12f), 0.0f, 0.4f);
        CreateLitMaterial("M_Metal", new Color(0.72f, 0.74f, 0.78f), 0.8f, 0.6f);
        CreateLitMaterial("M_Joint", new Color(0.85f, 0.60f, 0.18f), 0.6f, 0.6f);
        CreateLitMaterial("M_SpiderRed", new Color(0.78f, 0.10f, 0.12f), 0.0f, 0.4f);
        CreateLitMaterial("M_SpiderBlue", new Color(0.10f, 0.20f, 0.65f), 0.0f, 0.4f);

        Material web = GetOrCreateMaterial("M_Web", "Universal Render Pipeline/Unlit");
        web.SetColor("_BaseColor", new Color(0.95f, 0.95f, 0.95f));
        EditorUtility.SetDirty(web);

        AssetDatabase.SaveAssets();
    }

    static void CreateLitMaterial(string name, Color color, float metallic, float smoothness)
    {
        Material material = GetOrCreateMaterial(name, "Universal Render Pipeline/Lit");
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
    }

    static Material GetOrCreateMaterial(string name, string shaderName)
    {
        string path = MATERIALS_FOLDER + "/" + name + ".mat";
        Shader shader = Shader.Find(shaderName);
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = shader;
        }
        return material;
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

    static void BuildEnvironment()
    {
        Transform root = CreateRoot("Environment").transform;

        CreatePart(PrimitiveType.Cube, "Roof", root, new Vector3(0.0f, -0.25f, 3.0f), Vector3.zero, new Vector3(16.0f, 0.5f, 14.0f), "M_Roof");
        CreatePart(PrimitiveType.Cube, "ParapetLeft", root, new Vector3(-7.9f, 0.3f, 3.0f), Vector3.zero, new Vector3(0.2f, 0.6f, 14.0f), "M_Concrete");
        CreatePart(PrimitiveType.Cube, "ParapetRight", root, new Vector3(7.9f, 0.3f, 3.0f), Vector3.zero, new Vector3(0.2f, 0.6f, 14.0f), "M_Concrete");
        CreatePart(PrimitiveType.Cube, "ParapetNear", root, new Vector3(0.0f, 0.3f, -3.9f), Vector3.zero, new Vector3(16.0f, 0.6f, 0.2f), "M_Concrete");
        CreatePart(PrimitiveType.Cube, "ParapetFar", root, new Vector3(0.0f, 0.3f, 9.9f), Vector3.zero, new Vector3(16.0f, 0.6f, 0.2f), "M_Concrete");
        CreatePart(PrimitiveType.Cylinder, "PostLeft", root, new Vector3(-7.0f, 3.75f, 3.5f), Vector3.zero, new Vector3(0.25f, 3.75f, 0.25f), "M_Steel");
        CreatePart(PrimitiveType.Cylinder, "PostRight", root, new Vector3(7.0f, 3.75f, 3.5f), Vector3.zero, new Vector3(0.25f, 3.75f, 0.25f), "M_Steel");
        CreatePart(PrimitiveType.Cylinder, "Beam", root, new Vector3(0.0f, 7.5f, 3.5f), new Vector3(0.0f, 0.0f, 90.0f), new Vector3(0.2f, 7.0f, 0.2f), "M_Steel");
        CreatePart(PrimitiveType.Cylinder, "WaterTank", root, new Vector3(-6.0f, 1.2f, 8.0f), Vector3.zero, new Vector3(1.6f, 1.2f, 1.6f), "M_Steel");
        CreatePart(PrimitiveType.Cube, "Building_0", root, new Vector3(-30.0f, -2.0f, 10.0f), Vector3.zero, new Vector3(10.0f, 30.0f, 10.0f), "M_Building");
        CreatePart(PrimitiveType.Cube, "Building_1", root, new Vector3(-24.0f, -4.0f, 24.0f), Vector3.zero, new Vector3(9.0f, 26.0f, 9.0f), "M_Building");
        CreatePart(PrimitiveType.Cube, "Building_2", root, new Vector3(-12.0f, -6.0f, 32.0f), Vector3.zero, new Vector3(10.0f, 22.0f, 10.0f), "M_Building");
        CreatePart(PrimitiveType.Cube, "Building_3", root, new Vector3(2.0f, -5.0f, 36.0f), Vector3.zero, new Vector3(11.0f, 28.0f, 9.0f), "M_Building");
        CreatePart(PrimitiveType.Cube, "Building_4", root, new Vector3(-36.0f, 0.0f, 30.0f), Vector3.zero, new Vector3(12.0f, 38.0f, 12.0f), "M_Building");
        CreatePart(PrimitiveType.Cube, "Building_5", root, new Vector3(14.0f, -8.0f, 34.0f), Vector3.zero, new Vector3(9.0f, 20.0f, 10.0f), "M_Building");

        BuildVents(root);

        float[] anchorX = { -2.5f, 0.0f, 2.5f };
        for (int index = 0; index < anchorX.Length; index++)
        {
            GameObject anchor = new GameObject("Anchor_" + index);
            anchor.transform.SetParent(root, false);
            anchor.transform.localPosition = new Vector3(anchorX[index], 7.5f, 3.5f);
        }
    }

    static void BuildDrOctopus()
    {
        Transform root = CreateRoot("DrOctopus").transform;

        CreatePart(PrimitiveType.Cube, "LegLeft", root, new Vector3(-0.14f, 0.45f, 0.0f), Vector3.zero, new Vector3(0.2f, 0.9f, 0.24f), "M_Dark");
        CreatePart(PrimitiveType.Cube, "LegRight", root, new Vector3(0.14f, 0.45f, 0.0f), Vector3.zero, new Vector3(0.2f, 0.9f, 0.24f), "M_Dark");
        CreatePart(PrimitiveType.Cube, "Coat", root, new Vector3(0.0f, 1.2f, 0.0f), Vector3.zero, new Vector3(0.62f, 0.75f, 0.36f), "M_Coat");
        CreatePart(PrimitiveType.Cube, "CoatTail", root, new Vector3(0.0f, 0.72f, -0.08f), Vector3.zero, new Vector3(0.66f, 0.4f, 0.3f), "M_Coat");
        CreatePart(PrimitiveType.Cube, "ArmLeft", root, new Vector3(-0.4f, 1.2f, 0.05f), Vector3.zero, new Vector3(0.16f, 0.65f, 0.18f), "M_Coat");
        CreatePart(PrimitiveType.Cube, "ArmRight", root, new Vector3(0.4f, 1.2f, 0.05f), Vector3.zero, new Vector3(0.16f, 0.65f, 0.18f), "M_Coat");
        CreatePart(PrimitiveType.Sphere, "Head", root, new Vector3(0.0f, 1.78f, 0.0f), Vector3.zero, new Vector3(0.34f, 0.38f, 0.34f), "M_Skin");
        CreatePart(PrimitiveType.Sphere, "Hair", root, new Vector3(0.0f, 1.86f, -0.04f), Vector3.zero, new Vector3(0.36f, 0.3f, 0.36f), "M_Dark");
        CreatePart(PrimitiveType.Cube, "Harness", root, new Vector3(0.0f, 1.55f, -0.27f), Vector3.zero, new Vector3(0.7f, 0.65f, 0.18f), "M_Metal");
    }

    // Low blocks where Dr. Octopus can put his mechanical legs.
    public static void BuildVents(Transform root)
    {
        CreatePart(PrimitiveType.Cube, "Vent_0", root, new Vector3(-3.1f, 0.15f, -0.3f), Vector3.zero, new Vector3(1.8f, 0.3f, 1.4f), "M_Concrete");
        CreatePart(PrimitiveType.Cube, "Vent_1", root, new Vector3(3.0f, 0.25f, -0.2f), Vector3.zero, new Vector3(1.5f, 0.5f, 1.4f), "M_Concrete");
        CreatePart(PrimitiveType.Cube, "Vent_2", root, new Vector3(-5.6f, 0.2f, 2.5f), Vector3.zero, new Vector3(1.8f, 0.4f, 2.4f), "M_Concrete");
        CreatePart(PrimitiveType.Cube, "Vent_3", root, new Vector3(5.2f, 0.2f, 3.5f), Vector3.zero, new Vector3(1.4f, 0.4f, 2.6f), "M_Concrete");
        CreatePart(PrimitiveType.Cube, "Vent_4", root, new Vector3(0.5f, 0.2f, 6.6f), Vector3.zero, new Vector3(2.4f, 0.4f, 1.4f), "M_Concrete");
    }

    public static void SetupDrOctopus()
    {
        GameObject root = GameObject.Find("DrOctopus");
        DrOctopus drOctopus = root.GetComponent<DrOctopus>();
        if (drOctopus == null)
        {
            drOctopus = root.AddComponent<DrOctopus>();
        }
        drOctopus.viewCamera = GameObject.Find("Main Camera").transform;

        Transform environment = GameObject.Find("Environment").transform;
        string[] names = { "Roof", "ParapetLeft", "ParapetRight", "ParapetNear", "ParapetFar", "Vent_0", "Vent_1", "Vent_2", "Vent_3", "Vent_4" };
        drOctopus.groundObjects = new List<Transform>();
        for (int index = 0; index < names.Length; index++)
        {
            drOctopus.groundObjects.Add(environment.Find(names[index]));
        }
    }

    static void SetupCameraAndLight()
    {
        GameObject cameraObject = GameObject.Find("Main Camera");
        cameraObject.transform.position = new Vector3(7.5f, 5.0f, -6.5f);
        cameraObject.transform.rotation = Quaternion.Euler(10.36f, -40.76f, 0.0f);
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.fieldOfView = 55.0f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.36f, 0.42f, 0.60f);

        GameObject lightObject = GameObject.Find("Directional Light");
        lightObject.transform.rotation = Quaternion.Euler(50.0f, -30.0f, 0.0f);
        Light light = lightObject.GetComponent<Light>();
        light.intensity = 1.3f;
        light.shadows = LightShadows.Soft;
    }
}
