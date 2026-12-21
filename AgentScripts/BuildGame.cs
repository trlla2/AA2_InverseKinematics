using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildGame
{
    public static string All()
    {
        GameObject hud = BuildHud();
        Text statusText = CreateText("StatusText", hud.transform, new Vector2(0.5f, 1.0f), new Vector2(0.0f, -40.0f), new Vector2(1600.0f, 70.0f), 44, FontStyle.Bold, TextAnchor.MiddleCenter);
        Text statsText = CreateText("StatsText", hud.transform, new Vector2(0.0f, 0.0f), new Vector2(40.0f, 40.0f), new Vector2(500.0f, 140.0f), 32, FontStyle.Normal, TextAnchor.LowerLeft);

        BuildControls(hud.transform);

        GameManager gameManager = CreateRoot("GameManager").AddComponent<GameManager>();
        gameManager.drOctopus = GameObject.Find("DrOctopus").GetComponent<DrOctopus>();
        gameManager.spiderMan = GameObject.Find("SpiderMan").GetComponent<SpiderMan>();
        gameManager.arms = new List<MechanicalArm>
        {
            FindArm("Arm_UpperLeft"),
            FindArm("Arm_UpperRight"),
            FindArm("Arm_LowerLeft"),
            FindArm("Arm_LowerRight")
        };
        gameManager.statusText = statusText;
        gameManager.statsText = statsText;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "Game built";
    }

    public static void BuildControls(Transform hud)
    {
        Text controlsText = CreateText("ControlsText", hud, new Vector2(1.0f, 0.0f), new Vector2(-40.0f, 40.0f), new Vector2(500.0f, 140.0f), 32, FontStyle.Normal, TextAnchor.LowerRight);
        controlsText.text = "WASD: Move\nSPACE: Leg hover\nR: Release Spider-Man";
    }

    static MechanicalArm FindArm(string name)
    {
        return GameObject.Find(name).GetComponent<MechanicalArm>();
    }

    static GameObject BuildHud()
    {
        GameObject hud = CreateRoot("HUD");

        Canvas canvas = hud.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = hud.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920.0f, 1080.0f);
        scaler.matchWidthOrHeight = 0.5f;

        return hud;
    }

    static Text CreateText(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, FontStyle style, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;

        Outline outline = textObject.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2.0f, -2.0f);

        return text;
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
}
