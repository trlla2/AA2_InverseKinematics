using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Prepares the Spider-Man FBX files and builds his Animator Controller.
public static class BuildSpiderAnimator
{
    public const string MODEL = "Assets/spideerman/source/spiderman/spiderman/jumpUp.fbx";
    public const string CONTROLLER = "Assets/Animations/SpiderMan.controller";
    const string CLIPS_FOLDER = "Assets/spideerman/source/spiderman/spiderman/animations/";
    const float MODEL_SCALE = 100.0f; // the files are in centimeters exported as meters

    public static string All()
    {
        ImportFiles();
        BuildController();
        return "Spider-Man animator built";
    }

    public static AnimationClip LoadClip(string file)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(CLIPS_FOLDER + file + ".fbx"))
        {
            AnimationClip clip = asset as AnimationClip;
            if (clip != null && !clip.name.StartsWith("__preview"))
            {
                return clip;
            }
        }
        return null;
    }

    public static void ImportFiles()
    {
        ImportModel();
        ImportClip("stand", "Stand", true, true);
        ImportClip("run", "Run", true, true);
        ImportClip("swingStart", "SwingStart", false, false);
        ImportClip("hanging", "Hanging", true, false);
        ImportClip("swingEnd", "SwingEnd", false, false);
    }

    // The avatar stores the bone lengths, so it has to be created again when the scale changes.
    static void ImportModel()
    {
        ModelImporter model = (ModelImporter)AssetImporter.GetAtPath(MODEL);
        Animator animator = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL).GetComponent<Animator>();
        if (model.globalScale == MODEL_SCALE && animator != null && animator.avatar != null && animator.avatar.isValid)
        {
            return;
        }

        model.animationType = ModelImporterAnimationType.Generic;
        model.humanDescription = new HumanDescription();
        model.globalScale = MODEL_SCALE;
        model.SaveAndReimport();

        model.animationType = ModelImporterAnimationType.Human;
        model.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        model.SaveAndReimport();
    }

    // In place clips keep all the movement in the pose. The others keep the root settings of the FBX.
    static void ImportClip(string file, string clipName, bool loop, bool inPlace)
    {
        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(CLIPS_FOLDER + file + ".fbx");
        importer.globalScale = MODEL_SCALE;
        importer.sourceAvatar = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL).GetComponent<Animator>().avatar;

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
        }

        clips[0].name = clipName;
        clips[0].loopTime = loop;
        clips[0].loopPose = loop;
        if (inPlace)
        {
            clips[0].lockRootRotation = true;
            clips[0].lockRootHeightY = true;
            clips[0].lockRootPositionXZ = true;
            clips[0].keepOriginalOrientation = true;
            clips[0].keepOriginalPositionY = true;
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    // Idle and Run, plus a Swing sub state machine: SwingStart -> Hanging -> SwingEnd.
    static void BuildController()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Animations"))
        {
            AssetDatabase.CreateFolder("Assets", "Animations");
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(CONTROLLER);
        controller.AddParameter("Running", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Swinging", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Caught", AnimatorControllerParameterType.Bool);
        controller.AddParameter("SwingSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("RunSpeed", AnimatorControllerParameterType.Float);

        AnimatorStateMachine root = controller.layers[0].stateMachine;
        AnimatorState idle = AddState(root, "Idle", "stand", null, new Vector3(300.0f, 0.0f));
        AnimatorState run = AddState(root, "Run", "run", "RunSpeed", new Vector3(300.0f, 120.0f));
        root.defaultState = idle;

        AnimatorStateMachine swing = root.AddStateMachine("Swing", new Vector3(600.0f, 60.0f));
        AnimatorState start = AddState(swing, "SwingStart", "swingStart", "SwingSpeed", new Vector3(300.0f, 0.0f));
        AnimatorState hanging = AddState(swing, "Hanging", "hanging", null, new Vector3(300.0f, 100.0f));
        AnimatorState end = AddState(swing, "SwingEnd", "swingEnd", "SwingSpeed", new Vector3(300.0f, 200.0f));
        swing.defaultState = start;

        AddTransition(idle, run, 0.15f).AddCondition(AnimatorConditionMode.If, 0.0f, "Running");
        AddTransition(run, idle, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0.0f, "Running");
        AddTransition(idle, start, 0.1f).AddCondition(AnimatorConditionMode.If, 0.0f, "Swinging");
        AddTransition(run, start, 0.1f).AddCondition(AnimatorConditionMode.If, 0.0f, "Swinging");

        AnimatorStateTransition toHanging = AddTransition(start, hanging, 0.2f);
        toHanging.hasExitTime = true;
        toHanging.exitTime = 0.92f;

        AnimatorStateTransition toEnd = AddTransition(hanging, end, 0.12f);
        toEnd.AddCondition(AnimatorConditionMode.IfNot, 0.0f, "Swinging");
        toEnd.AddCondition(AnimatorConditionMode.IfNot, 0.0f, "Caught");

        AnimatorStateTransition toRun = AddTransition(end, run, 0.15f);
        toRun.hasExitTime = true;
        toRun.exitTime = 0.9f;
        toRun.AddCondition(AnimatorConditionMode.If, 0.0f, "Running");
        AnimatorStateTransition toIdle = AddTransition(end, idle, 0.15f);
        toIdle.hasExitTime = true;
        toIdle.exitTime = 0.9f;
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0.0f, "Running");

        AnimatorStateTransition caught = root.AddAnyStateTransition(hanging);
        caught.hasExitTime = false;
        caught.duration = 0.2f;
        caught.canTransitionToSelf = false;
        caught.AddCondition(AnimatorConditionMode.If, 0.0f, "Caught");

        AssetDatabase.SaveAssets();
    }

    static AnimatorState AddState(AnimatorStateMachine machine, string name, string file, string speedParameter, Vector3 position)
    {
        AnimatorState state = machine.AddState(name, position);
        state.motion = LoadClip(file);
        if (speedParameter != null)
        {
            state.speedParameterActive = true;
            state.speedParameter = speedParameter;
        }
        return state;
    }

    static AnimatorStateTransition AddTransition(AnimatorState from, AnimatorState to, float duration)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = duration;
        return transition;
    }
}
