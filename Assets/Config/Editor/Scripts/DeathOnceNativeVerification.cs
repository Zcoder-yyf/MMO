#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>One-shot read-only native death-clip verification in an isolated preview scene.</summary>
public static class DeathOnceNativeVerification
{
    private const string Work = "C:/Users/ROG/Documents/ChatGPT/MMORPG/tmp/player_death_once_20261118_1211";
    private const string Project = "C:/Users/ROG/Desktop/MMO/MMORPG";
    private const string ModelPath = "Assets/Res/Role/Anim/Animation/Humanoid/dead_01.fbx";
    private static string Marker => Path.Combine(Work, "death-native-request.txt");
    [Serializable] private sealed class Result
    {
        public bool passed;
        public int assertions;
        public string utc;
        public string clipPath;
        public string clipName;
        public bool importerLoopTime;
        public bool nativeClipLooping;
        public float clipLength;
        public float firstSampleTime;
        public float secondSampleTime;
        public float maxPositionDifference;
        public float maxRotationDifference;
        public int sampledBones;
        public float configuredDeathWait;
        public string poseSkippedReason;
        public List<string> errors = new List<string>();
        public string scope = "Actual importer, Die motion and preview Player_View Animator.Update. No network, Play Mode, asset/scene saves, rendering or trigger-reentry test.";
    }
    private struct Pose { public Transform bone; public Vector3 position; public Quaternion rotation; }

    [InitializeOnLoadMethod]
    private static void Schedule()
    {
        string current = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).TrimEnd('/', '\\');
        if (!string.Equals(current, Path.GetFullPath(Project).TrimEnd('/', '\\'), StringComparison.OrdinalIgnoreCase)
            || !File.Exists(Marker)) return;
        EditorApplication.delayCall += TryRun;
    }

    private static void TryRun()
    {
        if (!File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += TryRun;
            return;
        }
        File.Delete(Marker);
        Run();
    }

    private static void Check(Result result, bool condition, string message)
    {
        result.assertions++;
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Advance(Animator animator, float duration)
    {
        while (duration > 0f)
        {
            float step = Mathf.Min(duration, 1f / 60f);
            animator.Update(step);
            duration -= step;
        }
    }

    private static void Run()
    {
        Result result = new Result {utc = DateTime.UtcNow.ToString("O")};
        Scene preview = default(Scene);
        GameObject instance = null;
        try
        {
            ModelImporter importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            Check(result, importer != null, "Death model importer missing.");
            ModelImporterClipAnimation imported = Array.Find(importer.clipAnimations, entry => entry.name == "dead_01");
            Check(result, imported != null, "Explicit dead_01 import clip missing.");
            result.importerLoopTime = imported.loopTime;
            Check(result, !imported.loopTime, "dead_01 importer still enables Loop Time.");

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animation/Player.controller");
            Check(result, controller != null && controller.layers.Length > 0, "Player controller missing.");
            AnimatorState die = null;
            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
                if (child.state.name == "Die") { die = child.state; break; }
            Check(result, die != null && die.motion is AnimationClip, "Die does not use a real animation clip.");
            AnimationClip clip = (AnimationClip)die.motion;
            result.clipPath = AssetDatabase.GetAssetPath(clip);
            result.clipName = clip.name;
            result.clipLength = clip.length;
            result.nativeClipLooping = clip.isLooping;
            Check(result, result.clipPath == ModelPath && clip.name == "dead_01", "Die points at another clip.");
            Check(result, !clip.isLooping && clip.length > 0f, "Imported native Die clip still loops or has zero duration.");

            UnityEngine.Object config = AssetDatabase.LoadMainAssetAtPath("Assets/Config/ServerConfig.asset");
            Check(result, config != null, "Server config missing.");
            SerializedProperty wait = new SerializedObject(config).FindProperty("playerDieTime");
            Check(result, wait != null, "Configured death wait missing.");
            result.configuredDeathWait = wait.floatValue;
            Check(result, Mathf.Approximately(result.configuredDeathWait, 3f), "Existing 3-second death wait changed.");

            preview = EditorSceneManager.NewPreviewScene();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Player_View.prefab");
            Check(result, prefab != null, "Player_View prefab missing.");
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            instance.hideFlags = HideFlags.HideAndDontSave;
            Animator animator = instance.GetComponentInChildren<Animator>(true);
            Check(result, animator != null && animator.runtimeAnimatorController == controller, "Preview player uses another Animator/controller.");
            if (animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
            {
                result.poseSkippedReason = "Preview avatar is unavailable or non-humanoid; importer/controller/native clip checks passed, pose was not verified.";
            }
            else
            {
                animator.gameObject.SetActive(true);
                animator.enabled = true;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion = false;
                animator.speed = 1f;
                animator.Rebind();
                animator.Update(0f);
                foreach (AnimatorControllerParameter parameter in animator.parameters)
                    if (parameter.type == AnimatorControllerParameterType.Trigger) animator.ResetTrigger(parameter.nameHash);
                animator.Play(controller.layers[0].name + ".Die", 0, 0f);
                animator.Update(0f);
                result.firstSampleTime = clip.length * 1.05f;
                Advance(animator, result.firstSampleTime);
                Check(result, animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Animator.StringToHash("Die"), "Preview did not enter/stay in Die.");
                List<Pose> endPose = new List<Pose>();
                for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
                {
                    Transform bone = animator.GetBoneTransform((HumanBodyBones)i);
                    if (bone != null) endPose.Add(new Pose {bone = bone, position = bone.localPosition, rotation = bone.localRotation});
                }
                result.sampledBones = endPose.Count;
                Check(result, endPose.Count > 5, "Not enough real humanoid bones to verify terminal pose.");
                Advance(animator, clip.length * 0.2f);
                result.secondSampleTime = clip.length * 1.25f;
                foreach (Pose pose in endPose)
                {
                    result.maxPositionDifference = Mathf.Max(result.maxPositionDifference, Vector3.Distance(pose.position, pose.bone.localPosition));
                    result.maxRotationDifference = Mathf.Max(result.maxRotationDifference, Quaternion.Angle(pose.rotation, pose.bone.localRotation));
                }
                Check(result, animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Animator.StringToHash("Die"), "Animator left Die after the clip ended.");
                Check(result, result.maxPositionDifference < 0.001f && result.maxRotationDifference < 0.2f,
                    "Death terminal pose changed between 1.05 and 1.25 clip length (possible replay).");
            }
            result.passed = true;
        }
        catch (Exception exception) { result.errors.Add(exception.ToString()); }
        finally
        {
            try
            {
                if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
                if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            }
            catch (Exception cleanup) { result.passed = false; result.errors.Add("Preview cleanup: " + cleanup); }
            Directory.CreateDirectory(Work);
            File.WriteAllText(Path.Combine(Work, "death-native-results.json"), JsonUtility.ToJson(result, true));
            if (result.passed) Debug.Log("Death clip native verification passed. Bones=" + result.sampledBones + ", assertions=" + result.assertions);
            else Debug.LogError("Death clip native verification failed; see " + Path.Combine(Work, "death-native-results.json"));
        }
    }
}
#endif
