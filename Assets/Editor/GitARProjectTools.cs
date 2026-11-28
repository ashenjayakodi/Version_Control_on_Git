using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

[InitializeOnLoad]
public static class GitARProjectTools
{
    public const string ScenePath = "Assets/Scenes/GitARScene.unity";
    static GitARProjectTools()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("GitAR.BuildRequested", false) && EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                SessionState.SetBool("GitAR.BuildRequested", false);
                BuildAndroid();
                return;
            }
            // A fresh clone has no remembered scene. Never replace a saved or edited scene.
            var scene = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path) && !scene.isDirty && scene.rootCount <= 2)
                EditorSceneManager.OpenScene(ScenePath);
        };
    }
    [MenuItem("Git AR/Open application scene")]
    public static void OpenScene()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
    }
    [MenuItem("Git AR/Run project checks")]
    public static void Validate()
    {
        TestModel();
        TestQuiz();
        TestGuidedLesson();
        TestNarrationClips();
        Check(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath), "GitARScene included in build");
        var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        Check(settings && settings.Manager && settings.Manager.activeLoaders.Any(l => l.GetType().Name == "ARCoreLoader"), "Android ARCore provider enabled");
        Check(PlayerSettings.GetGraphicsAPIs(BuildTarget.Android).SequenceEqual(new[] { GraphicsDeviceType.OpenGLES3 }), "Android uses OpenGLES3");
        Check(PlayerSettings.Android.minSdkVersion >= AndroidSdkVersions.AndroidApiLevel25, "Android API >= 25");
        Check(PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64, "ARM64 enabled");
        Check(UnityEditor.XR.ARCore.ARCoreSettings.GetOrCreateSettings().depth == UnityEditor.XR.ARCore.ARCoreSettings.Requirement.Optional, "Depth hardware is optional for this plane-based app");
        foreach (string path in new[] { "Assets/Settings/Mobile_Renderer.asset", "Assets/Settings/PC_Renderer.asset" })
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            Check(renderer && renderer.rendererFeatures.Any(f => f is ARBackgroundRendererFeature), path + " renders AR camera background");
        }
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Check(UnityEngine.Object.FindFirstObjectByType<ARGitVisualizer>(), "Visualizer exists in scene");
        Check(UnityEngine.Object.FindFirstObjectByType<ARRaycastManager>(), "AR raycast manager exists");
        Check(UnityEngine.Object.FindFirstObjectByType<ARPlaneManager>(), "Plane manager exists");
        Check(UnityEngine.Object.FindFirstObjectByType<ARSession>(), "AR session exists");
        Check(UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length == 1, "Exactly one scene camera");
        Check(Camera.main && Camera.main.GetComponent<ARCameraBackground>().enabled, "AR background enabled in saved scene");
        Debug.Log("GIT_AR_CHECKS_PASSED: model behavior and Android project configuration");
    }
    static void TestModel()
    {
        var repo = new GitRepositoryModel(); var first = repo.Head;
        Check(repo.Commits.Count == 1 && repo.Branch == "main", "Initial history");
        repo.SwitchBranch();
        Check(repo.Commits.Count == 1 && repo.Feature == first, "Branch creation does not create a commit");
        repo.SwitchBranch(); repo.CommitChanges(); var main = repo.Head;
        repo.SwitchBranch(); repo.CommitChanges();
        Check(repo.Head.Parents.Single() == first, "Feature retains original branch point when main advances");
        repo.MergeFeature(); var merged = repo.Head; int count = repo.Commits.Count;
        Check(merged.Merge && merged.Parents.Count == 2 && merged.Parents[0] == main, "Merge has two correct parents");
        repo.MergeFeature(); Check(repo.Commits.Count == count, "Repeated merge does not create duplicate commits");
        repo.ToggleConflict(); count = repo.Commits.Count; repo.CommitChanges(); repo.SwitchBranch(); repo.MergeFeature();
        Check(repo.Conflict && repo.Commits.Count == count && !repo.OnFeature, "Unresolved conflict blocks edits");
        repo.ToggleConflict(); Check(!repo.Conflict && repo.Head.Merge && repo.Commits.Count == count + 1, "Resolution creates merge commit");
        repo.Reset(); Check(repo.Commits.Count == 1 && repo.Feature == null && !repo.Conflict, "Reset clears lesson state");
    }
    static void TestQuiz()
    {
        var quiz = new GitLessonQuiz();
        Check(GitLessonQuiz.Questions.Length == 5 && !quiz.Next() && !quiz.Answer(-1), "Quiz starts with five questions and guards invalid input");
        for (int i = 0; i < GitLessonQuiz.Questions.Length; i++)
        {
            Check(quiz.Answer(quiz.Current.CorrectIndex), "Quiz accepts answer for question " + (i + 1));
            int score = quiz.Score;
            Check(!quiz.Answer(quiz.Current.CorrectIndex) && quiz.Score == score, "Quiz prevents duplicate scoring");
            Check(quiz.Next(), "Quiz advances after an answer");
        }
        Check(quiz.Complete && quiz.Score == 5 && !quiz.Next(), "Quiz reports final score correctly");
        quiz.Reset();
        quiz.Answer((quiz.Current.CorrectIndex + 1) % 3);
        Check(quiz.Score == 0 && quiz.Answered, "Incorrect answers receive no point");
        quiz.Reset();
        Check(!quiz.Complete && !quiz.Answered && quiz.Index == 0 && quiz.Score == 0, "Quiz retry clears previous answers and score");
    }
    static void TestGuidedLesson()
    {
        var repo = new GitRepositoryModel();
        int[] counts = { 1, 2, 2, 3, 3, 4, 5, 7, 8, 8 };
        for (int repeat = 0; repeat < 2; repeat++)
        for (int i = 0; i < GitGuidedLesson.Count; i++)
        {
            int step = repeat == 0 ? i : GitGuidedLesson.Count - 1 - i;
            GitGuidedLesson.Apply(repo, step);
            Check(repo.Commits.Count == counts[step], "Guided step " + (step + 1) + " restores exact history");
            Check(repo.Conflict == (step == 7), "Conflict state is correct at step " + (step + 1));
            Check(repo.OnFeature == (step == 2 || step == 3), "HEAD is correct at step " + (step + 1));
        }
    }
    static void TestNarrationClips()
    {
        foreach (string key in GitNarration.ClipKeys)
        {
            var clip = Resources.Load<AudioClip>("Narration/" + key);
            Check(clip && clip.samples > 0 && clip.length > 0.5f && clip.length < 60f, "Narration clip imports correctly: " + key);
        }
    }
    [MenuItem("Git AR/Check narration playback in Play mode")]
    public static void TestNarrationPlayback()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isPaused) throw new Exception("Start Play mode before checking narration playback.");
        var narration = UnityEngine.Object.FindFirstObjectByType<GitNarration>();
        Check(narration, "Narration component starts with the lesson");
        bool wasMuted = narration.Muted;
        try
        {
            if (narration.Muted) narration.ToggleMute();
            narration.Play("Commit");
            Check(narration.IsSpeaking, "Narration AudioSource plays the commit explanation");
            narration.Play("Branch");
            Check(narration.CurrentClipKey == "Branch" && narration.IsSpeaking, "A new explanation replaces the previous clip");
            narration.ToggleMute();
            Check(!narration.IsSpeaking && !narration.CanReplay, "Mute stops narration and disables replay");
            narration.ToggleMute(); narration.Replay();
            Check(narration.IsSpeaking, "Replay restarts the current explanation");
            Debug.Log("GIT_AR_NARRATION_PLAYBACK_PASSED");
        }
        finally
        {
            narration.Stop();
            if (narration.Muted != wasMuted) narration.ToggleMute();
        }
    }
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception("Git AR check failed: " + message);
        Debug.Log("PASS: " + message);
    }
    [MenuItem("Git AR/Build Android APK")]
    public static void RequestAndroidBuild()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) { BuildAndroid(); return; }
        SessionState.SetBool("GitAR.BuildRequested", true);
        if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
        {
            SessionState.SetBool("GitAR.BuildRequested", false);
            throw new Exception("Could not switch to Android. Install Android Build Support through Unity Hub.");
        }
    }
    public static void BuildAndroid()
    {
        Validate();
        Directory.CreateDirectory("Builds/Android");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { ScenePath }, locationPathName = "Builds/Android/GitARLab.apk", target = BuildTarget.Android,
            options = BuildOptions.Development
        });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Android build failed: " + report.summary.result);
        Debug.Log("GIT_AR_ANDROID_BUILD_PASSED: " + report.summary.totalSize + " bytes");
    }
}
