using QinCanvasKit;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class QinStageClipAuthor
{
    private const string ROOT = "Assets/Resources/QinStageClips";
    private static AnimatorController controller;
    private static AnimationClip clip;
    private static float period;

    private static void Track(string _name, float _duration, float[] _lift, float[] _angle,
        float[] _pulse, float[] _flash)
    {
        period = _duration;
        clip = new AnimationClip { name = _name, frameRate = 60, wrapMode = WrapMode.Loop };
        Channel(nameof(QinStagePose.Lift), _lift);
        Channel(nameof(QinStagePose.Angle), _angle);
        Channel(nameof(QinStagePose.Pulse), _pulse);
        Channel(nameof(QinStagePose.Flash), _flash);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, ROOT + "/" + _name + ".anim");
        AnimatorState state = controller.layers[0].stateMachine.AddState(_name);
        state.motion = clip;
        state.writeDefaultValues = false;
    }

    private static void Channel(string _property, float[] _values)
    {
        AnimationCurve curve = new AnimationCurve();
        for (int i = 0; i < _values.Length; i++)
            curve.AddKey(new Keyframe(i * period / (_values.Length - 1), _values[i], 0, 0));
        for (int i = 1; i < curve.length - 1; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
        }
        clip.SetCurve("", typeof(QinStagePose), _property, curve);
    }

    // Seed an empty kit. For an existing theme, edit its saved clips without regenerating them.
    [MenuItem("QinStage/Author animation library")]
    public static void Create()
    {
        if (AssetDatabase.IsValidFolder(ROOT))
            throw new System.InvalidOperationException("Preserve the authored animation library");
        AssetDatabase.CreateFolder("Assets/Resources", "QinStageClips");
        controller = AnimatorController.CreateAnimatorControllerAtPath(ROOT + "/Stage.controller");
        float[] steady = { 0, 0 };
        Track("Crown", 3.8f, new[] {0f, 0, 5, 3, 0}, new[] {-1f, 1, -1}, new[] {0f, .018f, 0}, new[] {0f, 0, 1, .1f, 0});
        Track("Nod", 4.6f, new[] {0f, 3, 3, -1, 0}, new[] {0f, 0, -4, 1, 0}, new[] {0f, .027f, 0}, new[] {0f, 0, .9f, 0, 0});
        Track("Ruby", 2.9f, new[] {-2f, 2, -2}, new[] {2f, -2, 2}, new[] {0f, .035f, 0, .014f, 0}, new[] {0f, 1, 0, .25f, 0});
        Track("Moon", 5.2f, new[] {-3f, 4, -3}, new[] {-6f, 4, -6}, steady, new[] {0f, .2f, .9f, 0});
        Track("Snowflake", 6, new[] {3f, -2, 3}, new[] {-22f, 23, -22}, steady, new[] {.2f, 1, 0, .2f});
        Track("Pine", 4, steady, new[] {-2.4f, 2.8f, -1, 1, -2.4f}, steady, new[] {0f, 0, .8f, 0});
        Track("Crystal", 3.5f, new[] {-2f, 4, -2}, new[] {-1f, 1, -1}, new[] {0f, .023f, 0}, new[] {0f, .2f, 1, .3f, 0});
        Track("Dial", 5, new[] {2f, -2, 2}, steady, steady, new[] {0f, 1, 0, 0});
        Track("Diamond", 3.2f, new[] {-3f, 4, -3}, new[] {3f, -3, 3}, new[] {0f, .02f, 0}, new[] {1f, 0, 0, 1});
        Track("Bell", 3.6f, steady, new[] {0f, -10, 8, -5, 2.5f, -1, 0, 0, 0}, steady, new[] {0f, .95f, .65f, .26f, 0, 0, 0, 0, 0});
        Track("Guardian", 3.8f, new[] {0f, 1, 3.5f, 1, 0}, new[] {0f, 1.15f, 0}, steady, new[] {0f, .13f, .9f, .35f, 0});
        Track("Tail", 4.9f, new[] {0f, 1, 0}, new[] {-1f, -1, 5.7f, 3.2f, -1}, steady, new[] {0f, 0, .9f, .45f, 0});
        Track("Lantern", 3.2f, steady, new[] {-7f, 7, -7}, steady, new[] {.35f, .85f, .52f, 1, .35f});
        Track("Needle", 5.6f, steady, new[] {0f, -41, -18, -25, -23, 27, -9, 3, 0}, steady, new[] {0f, 1, 0, 0, .8f, 0, 0});
        Track("Arrow", 4.2f, steady, new[] {0f, 0, 7, -48, -181, -317, -364, -360, -360}, steady, new[] {0f, 0, 0, .82f, 0});
        Track("Arrival", .38f, new[] {0f, -6, 2, 0, 0}, steady, new[] {0f, -.065f, .041f, -.008f, 0}, new[] {0f, 1, .46f, .09f, 0});
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Clips] saved=" + controller.animationClips.Length);
    }
}
