#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class CharacterAnimationSetup
{
    const string TexturePath = "Assets/Character.png";
    const string SlicesJsonPath = "Assets/Sprites/Character/slices.json";
    const string AnimFolder = "Assets/Animations/Character";
    const string ControllerPath = AnimFolder + "/Player.controller";

    [MenuItem("Jump Game/Build Character Animations")]
    public static void BuildFromMenu() => Build();

    public static void Build()
    {
        if (!File.Exists(SlicesJsonPath))
        {
            Debug.LogError($"슬라이스 데이터가 없습니다: {SlicesJsonPath}\nTools/slice_character.py 를 먼저 실행하세요.");
            return;
        }

        var slices = SliceManifest.Load(SlicesJsonPath);
        ApplySpriteSheet(slices);
        AssetDatabase.Refresh();

        var sprites = LoadGameplaySprites();
        if (sprites.Count == 0)
        {
            Debug.LogError("Character.png에서 게임플레이 스프라이트를 찾지 못했습니다.");
            return;
        }

        EnsureFolder(AnimFolder);

        var idle = CreateClip("Player_Idle", Pick(sprites, "idle"), 0.2f, true);
        var run = CreateClip("Player_Run", PickSequence(sprites, "run_right", 6), 0.09f, true);
        var jump = CreateClip("Player_Jump", PickSequence(sprites, "jump", 6), 0.07f, false);
        var fall = CreateClip("Player_Fall", PickSequence(sprites, "fall", 3), 0.1f, true);
        var land = CreateClip("Player_Land", PickSequence(sprites, "land", 3), 0.08f, false);

        BuildAnimatorController(idle, run, jump, fall, land);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("캐릭터 애니메이션 생성 완료: " + ControllerPath);
    }

    static void ApplySpriteSheet(List<SliceEntry> slices)
    {
        var importer = AssetImporter.GetAtPath(TexturePath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("TextureImporter를 찾을 수 없습니다: " + TexturePath);
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = 100f;

        var meta = new List<SpriteMetaData>(slices.Count);
        foreach (var s in slices)
        {
            var r = s.unity_rect;
            meta.Add(new SpriteMetaData
            {
                name = s.name,
                rect = new Rect(r[0], r[1], r[2], r[3]),
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, 0.12f),
                border = Vector4.zero
            });
        }

        importer.spritesheet = meta.ToArray();
        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();
    }

    static Dictionary<string, Sprite> LoadGameplaySprites()
    {
        return AssetDatabase.LoadAllAssetsAtPath(TexturePath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);
    }

    static Sprite[] Pick(Dictionary<string, Sprite> map, string name) =>
        map.TryGetValue(name, out var s) ? new[] { s } : Array.Empty<Sprite>();

    static Sprite[] PickSequence(Dictionary<string, Sprite> map, string prefix, int count)
    {
        var list = new List<Sprite>(count);
        for (var i = 1; i <= count; i++)
        {
            var key = $"{prefix}_{i}";
            if (map.TryGetValue(key, out var s))
                list.Add(s);
        }

        return list.ToArray();
    }

    static AnimationClip CreateClip(string clipName, Sprite[] frames, float frameTime, bool loop)
    {
        if (frames == null || frames.Length == 0)
        {
            Debug.LogWarning($"프레임 없음: {clipName}");
            return null;
        }

        var path = $"{AnimFolder}/{clipName}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { frameRate = 60f };
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.name = clipName;

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length];
        for (var i = 0; i < frames.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i * frameTime,
                value = frames[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    static void BuildAnimatorController(
        AnimationClip idle,
        AnimationClip run,
        AnimationClip jump,
        AnimationClip fall,
        AnimationClip land)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        while (controller.parameters.Length > 0)
            controller.RemoveParameter(0);

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Land", AnimatorControllerParameterType.Trigger);

        var root = controller.layers[0].stateMachine;
        foreach (var child in root.states.ToArray())
            root.RemoveState(child.state);
        foreach (var t in root.anyStateTransitions.ToArray())
            root.RemoveAnyStateTransition(t);

        var stIdle = root.AddState("Idle", new Vector3(300, 0, 0));
        var stRun = root.AddState("Run", new Vector3(300, 80, 0));
        var stJump = root.AddState("Jump", new Vector3(550, 160, 0));
        var stFall = root.AddState("Fall", new Vector3(550, 40, 0));
        var stLand = root.AddState("Land", new Vector3(300, -90, 0));

        stIdle.motion = idle;
        stRun.motion = run;
        stJump.motion = jump;
        stFall.motion = fall;
        stLand.motion = land;
        root.defaultState = stIdle;

        AddTransition(stIdle, stRun, AnimatorConditionMode.Greater, 0.15f, "Speed");
        AddTransition(stRun, stIdle, AnimatorConditionMode.Less, 0.15f, "Speed");

        var toJump = AddTransition(stIdle, stJump, AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        toJump.AddCondition(AnimatorConditionMode.Greater, 0.35f, "VerticalVelocity");
        var runJump = AddTransition(stRun, stJump, AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        runJump.AddCondition(AnimatorConditionMode.Greater, 0.35f, "VerticalVelocity");

        var toFall = AddTransition(stIdle, stFall, AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        toFall.AddCondition(AnimatorConditionMode.Less, -0.35f, "VerticalVelocity");
        var runFall = AddTransition(stRun, stFall, AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        runFall.AddCondition(AnimatorConditionMode.Less, -0.35f, "VerticalVelocity");

        var jumpFall = AddTransition(stJump, stFall, AnimatorConditionMode.Less, -0.2f, "VerticalVelocity");
        jumpFall.hasExitTime = false;
        jumpFall.duration = 0.05f;

        var anyLand = root.AddAnyStateTransition(stLand);
        anyLand.AddCondition(AnimatorConditionMode.If, 0f, "Land");
        anyLand.hasExitTime = false;
        anyLand.duration = 0.02f;

        var landIdle = AddTransition(stLand, stIdle, AnimatorConditionMode.If, 0f, "IsGrounded");
        landIdle.hasExitTime = true;
        landIdle.exitTime = 0.85f;
        landIdle.duration = 0.05f;

        EditorUtility.SetDirty(controller);
    }

    static AnimatorStateTransition AddTransition(
        AnimatorState from,
        AnimatorState to,
        AnimatorConditionMode mode,
        float threshold,
        string param)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0.08f;
        t.AddCondition(mode, threshold, param);
        return t;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        var name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent ?? "Assets", name);
    }

    [Serializable]
    sealed class SliceManifest
    {
        public SliceEntry[] sprites;

        public static List<SliceEntry> Load(string path)
        {
            var json = File.ReadAllText(path);
            var data = JsonUtility.FromJson<SliceManifest>(json);
            return data?.sprites?.ToList() ?? new List<SliceEntry>();
        }
    }

    [Serializable]
    sealed class SliceEntry
    {
        public string name;
        public int[] unity_rect;
    }
}
#endif
