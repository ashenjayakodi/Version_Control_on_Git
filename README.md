# Git AR Lab

Interactive, in-memory Git lesson with a desktop preview and Android AR mode.
The buttons teach Git concepts; they do not access or change a real Git repository.

## Open after cloning

1. Clone the repository, including `ContentPackages` (the XR simulation package is stored here).
2. In Unity Hub choose **Add project from disk** and select the folder containing `Assets`, `Packages` and `ProjectSettings`.
3. Use **Unity 6000.3.26f1** and let the first import finish.
4. Open **Assets/Scenes/GitARScene.unity** (double-click), or choose **Git AR > Open application scene**.
5. Press Play. The preview graph and interface are created when Play starts.

An empty **Untitled** scene after cloning does not mean your assets are missing. Unity's local scene history is not committed to Git. The application scene is `GitARScene`, not `SampleScene`. A fresh empty scene is now opened automatically when possible.

## Try the lesson

Use **Next** and **Back** to follow ten guided pages: initial commit, commit, branch, feature work, switch, main work, merge, conflict, resolution, and review. The page counter, explanation, command and graph stay in sync. Going back restores that step exactly; advancing again never duplicates commits.
Cyan is main, violet is feature/auth, gold is HEAD. Branch creation moves a pointer without creating a commit. Merge uses an explicit `--no-ff` lesson so two parents remain visible. Conflict lesson stages different edits to one line; Resolve chooses timeout = 60 and creates a merge commit. The guided lesson replaces the free-form action grid. Back is disabled on the first page; Next becomes Start quiz only on the last page.

On the final review page, tap **Start quiz**. Answer five multiple-choice questions about commits, branches, HEAD, merges and conflicts. Each answer shows a short explanation; the result screen gives your score out of five. Use **Try again** to restart the quiz, or **Back to lesson** to return to the same graph. The quiz does not interrupt individual Git actions.

Short English voice explanations play for the introduction, surface placement, commits, branching, switching, merging, conflicts, resolution and reset. The quiz reads its questions and explains the answers too. **Voice: on/off** mutes narration immediately and remembers your choice; **Replay voice** repeats the current explanation. Both controls are also available inside the quiz. Each page plays only its own explanation, with matching text on screen. Next and Back replace the previous speech instead of queuing overlapping clips.

Speech is bundled as audio clips and works offline in the editor and on Android. No microphone, speech service, API key or account is used. The original scripts are in `Tools/Narration/NarrationScripts.json`; the optional Windows PowerShell 5.1 generator uses Microsoft Zira (en-US) at a slower 0.84 speaking rate, an installed Windows speech voice to recreate the WAV files. Only generated audio is included in the app.

The desktop preview uses a virtual plinth and an angled 3D camera. Hold the right mouse button and drag to rotate horizontally or vertically; scroll to zoom and use Recenter to restore the view. This preview does not validate real camera tracking.

For a sharp editor preview, choose the fixed Full HD portrait resolution in the Game view and fit it to the window using the Scale slider. A low-resolution aspect-ratio preview enlarged above 1x can look blurry. The mobile renderer uses full render scale and 4x MSAA; its performance still needs checking on the target phone.

## Android AR

- Install Android Build Support, SDK/NDK and OpenJDK for this editor through Unity Hub.
- Build Profiles > Android > Switch Platform. GitARScene is the application build scene.
- Project uses AR Foundation/ARCore 6.3.5, ARCore enabled on Android, IL2CPP + ARM64, OpenGLES3, minimum Android API 25, and AR camera background renderer features. ARCore depth support is optional because the lesson uses planes and anchors.
- Build and Run to an **ARCore-supported Android phone** with Google Play Services for AR available. Allow camera permission on the phone.
- Slowly scan a well-lit, textured table or floor. Aim the center ring at the surface and tap **Place graph** (or tap away from the interface).
- Graph content is attached to a local AR anchor. Walk around it. **Move graph** rescans a surface while keeping the current history. **Back** reviews earlier history at the current placement.
- If tracking pauses, move slowly back toward the scanned surface. No cloud anchors, account, or camera recording are used.
- iOS is not configured: this repository has no ARKit provider. It needs separate iOS/ARKit setup and a Mac for an iOS build.

## Checks and builds

Use **Git AR > Run project checks** to verify model behavior and saved Android configuration. Use **Git AR > Build Android APK** for a development APK; the first Android import/build may take several minutes.
For command-line validation (close the project in the editor first):

    Unity.exe -batchmode -quit -projectPath <project-folder> -executeMethod GitARProjectTools.Validate -logFile <check-log>

For an Android development APK:

    Unity.exe -batchmode -quit -buildTarget Android -projectPath <project-folder> -executeMethod GitARProjectTools.BuildAndroid -logFile <build-log>

Output: `Builds/Android/GitARLab.apk` (ignored by Git). A successful build is not a substitute for testing permission handling, plane detection, anchor stability and the interface on a real phone.

## Main code

- `Assets/Scripts/GitRepositoryModel.cs`: commit parents, branch pointers, merges, conflict lesson, reset.
- `Assets/Scripts/ARGitVisualizer.cs`: AR placement and anchors, desktop preview, graph objects and labels.
- `Assets/Scripts/GitARInterface.cs`: responsive interface, safe area and button states.
- `Assets/Scripts/GitARInterface.Quiz.cs`: quiz overlay, answers, explanations and results.
- `Assets/Scripts/GitGuidedLesson.cs`: deterministic page states and matching explanations.
- `Assets/Scripts/GitARInterface.Lesson.cs`: Back/Next navigation and page layout.
- `Assets/Scripts/GitLessonQuiz.cs`: five questions, scoring and retry state.
- `Assets/Scripts/GitNarration.cs`: offline audio playback, interruption, mute and replay.
- `Assets/Scripts/GitARInterface.Narration.cs`: narration controls in the lesson and quiz.
- `Assets/Editor/GitARProjectTools.cs`: opening the right scene, checks and Android build entry point.
