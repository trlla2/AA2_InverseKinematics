using UnityEditor;
using UnityEngine;

public static class SpiderInspect
{
    const string ROOT = "Assets/spideerman/source/spiderman/spiderman/";

    [MenuItem("AA2/Inspect Spider-Man")]
    static void Inspect()
    {
        BuildSpiderAnimator.All();
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ROOT + "jumpUp.fbx");
        string text = "";
        
        Debug.Log("AA2I bones " + text);
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) { string m = ""; foreach (Material x in r.sharedMaterials) m += (x == null ? "null" : x.name + ":" + x.shader.name + ":" + (x.mainTexture != null ? x.mainTexture.name : "notex")) + ","; Debug.Log("AA2I renderer " + r.name + " " + r.GetType().Name + " mats " + m); }

        GameObject instance = Object.Instantiate(model);
        instance.transform.position = Vector3.zero;
        Animator animator = instance.GetComponent<Animator>();
        Debug.Log("AA2I avatar valid=" + (animator.avatar != null && animator.avatar.isValid) + " human=" + (animator.avatar != null && animator.avatar.isHuman) + " scale=" + animator.humanScale + " root scale " + instance.transform.localScale);

        foreach (string file in new string[] { "animations/stand", "animations/run", "animations/swingStart", "animations/hanging", "animations/swingEnd" })
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ROOT + file + ".fbx"))
            {
                AnimationClip clip = asset as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview")) continue;
                AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(clip);
                Debug.Log("AA2I clip " + file + " '" + clip.name + "' len=" + clip.length.ToString("F2") + " human=" + clip.isHumanMotion + " loop=" + s.loopTime + " bakeRot=" + s.loopBlendOrientation + " bakeY=" + s.loopBlendPositionY + " bakeXZ=" + s.loopBlendPositionXZ + " keepY=" + s.keepOriginalPositionY + " feet=" + s.heightFromFeet + " avgSpeed=" + clip.averageSpeed);
                string line = "";
                for (int i = 0; i <= 20; i++)
                {
                    float t = clip.length * i / 20.0f;
                    AnimationMode.StartAnimationMode();
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(instance, clip, t);
                    AnimationMode.EndSampling();
                    Vector3 hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                    Vector3 head = animator.GetBoneTransform(HumanBodyBones.Head).position;
                    Vector3 lh = animator.GetBoneTransform(HumanBodyBones.LeftHand).position;
                    Vector3 rh = animator.GetBoneTransform(HumanBodyBones.RightHand).position;
                    Vector3 lf = animator.GetBoneTransform(HumanBodyBones.LeftFoot).position; Vector3 rf = animator.GetBoneTransform(HumanBodyBones.RightFoot).position;
                    line += "\n" + t.ToString("F2") + "" + instance.transform.position.ToString("F2") + " hips" + hips.ToString("F2") + " headY " + head.y.ToString("F2") + " LH" + lh.ToString("F2") + " RH" + rh.ToString("F2") + " LF" + lf.ToString("F2") + " RF" + rf.ToString("F2") + " fwd" + instance.transform.forward.ToString("F1");
                    AnimationMode.StopAnimationMode();
                }
                Debug.Log("AA2I samples " + file + line);
            }
        }
        Object.DestroyImmediate(instance);
    }
}
