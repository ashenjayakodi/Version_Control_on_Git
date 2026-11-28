using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;

public class ARGitVisualizer : MonoBehaviour
{
    // Preserve references stored in the original scene.
    public GameObject commitNodePrefab, headPointerPrefab, conflictMarkerPrefab;
    public Material mainBranchMat, featureBranchMat, headMat, conflictMat;
    public TextMeshProUGUI statusAndCodeText;
    public GitRepositoryModel Repository { get; private set; }
    public GitNarration Narration { get; private set; }
    public int LessonStep { get; private set; }
    public bool IsPlaced => graphRoot != null;
    public bool IsMobileAR { get; private set; }
    public string PlacementStatus { get; private set; }
    const int MaxCommits = 24;
    readonly List<Material> ownedMaterials = new List<Material>();
    readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
    readonly List<Transform> labels = new List<Transform>();
    readonly Dictionary<GitRepositoryModel.Commit, Vector3> positions = new Dictionary<GitRepositoryModel.Commit, Vector3>();
    Camera viewCamera;
    ARRaycastManager raycasts;
    ARPlaneManager planes;
    ARAnchorManager anchors;
    ARAnchor anchor;
    GameObject graphRoot, graphVisuals, reticle, previewStage;
    Transform head;
    Pose placementPose;
    bool validSurface, placing;
    int placementGeneration;
    Material railMat, stageMat;
    float orbit = 25f;
    float previewElevation = 32f;
    float previewZoom = 1f;

    void Awake()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        IsMobileAR = true;
#else
        IsMobileAR = false;
#endif
        Repository = new GitRepositoryModel();
        mainBranchMat = MakeMaterial(new Color(0.15f, 0.88f, 0.94f));
        featureBranchMat = MakeMaterial(new Color(0.67f, 0.47f, 1f));
        headMat = MakeMaterial(new Color(1f, 0.79f, 0.25f));
        conflictMat = MakeMaterial(new Color(1f, 0.35f, 0.39f));
        railMat = MakeMaterial(new Color(0.17f, 0.28f, 0.38f));
        stageMat = MakeMaterial(new Color(0.035f, 0.065f, 0.10f));
    }
    void Start()
    {
        viewCamera = Camera.main;
        Narration = gameObject.AddComponent<GitNarration>();
        gameObject.AddComponent<GitARInterface>().Initialize(this);
        if (!viewCamera) { PlacementStatus = "Camera missing. Open Assets/Scenes/GitARScene."; return; }
        viewCamera.nearClipPlane = 0.01f;
        if (IsMobileAR) SetupMobileAR(); else SetupPreview();
        Narration.Play(IsMobileAR ? "Scan" : "Lesson1");
    }
    void SetupMobileAR()
    {
        raycasts = GetComponent<ARRaycastManager>(); planes = GetComponent<ARPlaneManager>();
        anchors = GetComponent<ARAnchorManager>() ?? gameObject.AddComponent<ARAnchorManager>();
        if (!raycasts || !planes) { PlacementStatus = "AR setup missing. Open GitARScene."; return; }
        planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        var origin = GetComponent<XROrigin>(); if (origin) origin.CameraYOffset = 0f;
        // On phones the AR camera background, manager and pose driver remain enabled.
        reticle = new GameObject("Surface placement ring");
        var ring = reticle.AddComponent<LineRenderer>();
        ring.sharedMaterial = mainBranchMat; ring.useWorldSpace = false; ring.loop = true;
        ring.widthMultiplier = 0.003f; ring.positionCount = 64;
        for (int i = 0; i < 64; i++)
        {
            float a = i * Mathf.PI * 2f / 64;
            ring.SetPosition(i, new Vector3(Mathf.Cos(a) * 0.055f, 0.004f, Mathf.Sin(a) * 0.055f));
        }
        reticle.SetActive(false);
        PlacementStatus = "Move your phone slowly to scan a well-lit table or floor.";
    }
    void SetupPreview()
    {
        foreach (var session in FindObjectsByType<ARSession>(FindObjectsSortMode.None)) session.enabled = false;
        foreach (var behaviour in viewCamera.GetComponents<MonoBehaviour>())
            if (behaviour is ARCameraBackground || behaviour is ARCameraManager || behaviour.GetType().Name.Contains("PoseDriver")) behaviour.enabled = false;
        var pm = GetComponent<ARPlaneManager>(); if (pm) pm.enabled = false;
        var rm = GetComponent<ARRaycastManager>(); if (rm) rm.enabled = false;
        viewCamera.transform.SetParent(null, true);
        viewCamera.clearFlags = CameraClearFlags.SolidColor;
        viewCamera.backgroundColor = new Color(0.025f, 0.045f, 0.075f);
        viewCamera.fieldOfView = 44;
        previewStage = Primitive("Preview plinth", PrimitiveType.Cylinder, null, stageMat);
        previewStage.transform.position = new Vector3(0, -0.045f, 0);
        previewStage.transform.localScale = new Vector3(1.3f, 0.04f, 0.85f);
        PlaceGraph(new Pose(Vector3.zero, Quaternion.identity));
        PlacementStatus = "3D PREVIEW / Right-drag to rotate / Scroll to zoom";
    }
    void Update()
    {
        if (IsMobileAR) UpdatePlacement();
        else if (viewCamera)
        {
            if (Mouse.current != null)
            {
                if (Mouse.current.rightButton.isPressed)
                {
                    var delta = Mouse.current.delta.ReadValue();
                    orbit += delta.x * 0.15f;
                    previewElevation = Mathf.Clamp(previewElevation - delta.y * 0.12f, 15f, 65f);
                }
                float wheel = Mouse.current.scroll.ReadValue().y;
                // Support both normalized wheel steps and older raw Windows deltas.
                if (Mathf.Abs(wheel) > 20f) wheel /= 120f;
                previewZoom = Mathf.Clamp(previewZoom * Mathf.Exp(-wheel * 0.16f), 0.65f, 1.8f);
            }
            // Frame the visible history, rather than a large empty tabletop.
            float historyWidth = Mathf.Min(1.05f, (Repository.Commits.Count - 1) * 0.13f);
            float frameWidth = Mathf.Clamp(historyWidth + 0.25f, 0.95f, 1.30f);
            float distance = Mathf.Max(0.95f, frameWidth / Mathf.Max(0.35f, viewCamera.aspect)) * previewZoom;
            viewCamera.transform.position = Quaternion.Euler(0, orbit, 0) * new Vector3(0, distance * Mathf.Tan(previewElevation * Mathf.Deg2Rad), -distance);
            // Keep the graph above the bottom controls in the portrait preview.
            viewCamera.transform.LookAt(new Vector3(0, -0.10f, -0.03f));
        }
        if (head)
        {
            var p = head.localPosition; p.y = 0.18f + Mathf.Sin(Time.time * 2.5f) * 0.008f; head.localPosition = p;
            head.localRotation = Quaternion.Euler(45, Time.time * 35, 45);
        }
    }
    void LateUpdate()
    {
        if (!viewCamera) return;
        foreach (var label in labels) if (label) label.rotation = viewCamera.transform.rotation;
    }
    void UpdatePlacement()
    {
        if (!raycasts || !planes || !viewCamera || placing) return;
        bool tracking = ARSession.state == ARSessionState.SessionTracking;
        if (IsPlaced)
        {
            PlacementStatus = tracking ? "AR LIVE / Walk around your Git graph" : "Tracking paused. Move slowly toward the surface."; return;
        }
        if (!tracking)
        {
            validSurface = false; if (reticle) reticle.SetActive(false);
            PlacementStatus = ARSession.state == ARSessionState.Unsupported
                ? "AR unavailable. Use an ARCore-supported Android phone."
                : "Waiting for tracking. Allow camera access and scan a well-lit surface."; return;
        }
        validSurface = raycasts.Raycast(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), hits, TrackableType.PlaneWithinPolygon);
        if (validSurface)
        {
            placementPose = hits[0].pose;
            reticle.transform.SetPositionAndRotation(placementPose.position, placementPose.rotation);
        }
        reticle.SetActive(validSurface);
        PlacementStatus = validSurface ? "Surface found. Tap the ring or Place graph." : "Aim at a table or floor. Move slowly until the ring appears.";
        var touch = Touchscreen.current;
        if (validSurface && touch != null && touch.primaryTouch.press.wasPressedThisFrame)
        {
            var results = new List<RaycastResult>();
            if (EventSystem.current) EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = touch.primaryTouch.position.ReadValue() }, results);
            if (results.Count == 0) PlaceOnSurface();
        }
    }
    public async void PlaceOnSurface()
    {
        if (!IsMobileAR || !validSurface || placing || IsPlaced || ARSession.state != ARSessionState.SessionTracking) return;
        placing = true; int generation = ++placementGeneration; PlacementStatus = "Anchoring your graph...";
        Pose pose = placementPose;
        try
        {
            var result = await anchors.TryAddAnchorAsync(pose);
            if (!this || generation != placementGeneration)
            {
                if (result.status.IsSuccess() && anchors) anchors.TryRemoveAnchor(result.value); return;
            }
            if (!result.status.IsSuccess()) { PlacementStatus = "Could not anchor here. Scan another surface and retry."; validSurface = false; return; }
            anchor = result.value;
            var towardViewer = Vector3.ProjectOnPlane(viewCamera.transform.position - pose.position, Vector3.up);
            pose.rotation = towardViewer.sqrMagnitude > 0.001f ? Quaternion.LookRotation(-towardViewer) : Quaternion.identity;
            PlaceGraph(pose); graphRoot.transform.SetParent(anchor.transform, true); reticle.SetActive(false);
            Narration.Play("Lesson" + (LessonStep + 1));
        }
        catch (Exception exception)
        {
            Debug.LogWarning("AR placement failed: " + exception.Message); PlacementStatus = "Placement failed. Scan the surface and retry.";
        }
        finally { placing = false; }
    }
    void PlaceGraph(Pose pose)
    {
        graphRoot = new GameObject("Git repository graph"); graphRoot.transform.SetPositionAndRotation(pose.position, pose.rotation); Redraw();
    }
    public void ApplyLessonStep(int step) { GitGuidedLesson.Apply(Repository, step); LessonStep = step; if (IsPlaced) Redraw(); }
    public void GitCommit() { if (CanEdit()) { Repository.CommitChanges(); Redraw(); Narration.Play("Commit"); } }
    public void GitBranchOrSwitch()
    {
        if (!IsPlaced || Repository.Conflict) return;
        bool creating = Repository.Feature == null;
        Repository.SwitchBranch(); Redraw(); Narration.Play(creating ? "Branch" : "Switch");
    }
    public void GitMerge()
    {
        if (!CanEdit()) return;
        int count = Repository.Commits.Count;
        Repository.MergeFeature(); Redraw(); Narration.Play(Repository.Commits.Count > count ? "Merge" : "NothingToMerge");
    }
    public void ToggleConflictDemo()
    {
        if (!IsPlaced || (!Repository.Conflict && Repository.Commits.Count > MaxCommits - 3)) return;
        Repository.ToggleConflict(); Redraw(); Narration.Play(Repository.Conflict ? "Conflict" : "Resolved");
    }
    bool CanEdit() => IsPlaced && !Repository.Conflict && Repository.Commits.Count < MaxCommits;
    public bool AtLimit => Repository.Commits.Count >= MaxCommits;
    public bool CanStartConflict => Repository.Conflict || Repository.Commits.Count <= MaxCommits - 3;
    public bool CanPlace => IsMobileAR && validSurface && !placing && !IsPlaced;
    public void ResetRepository() { Repository.Reset(); if (IsPlaced) Redraw(); Narration.Play("Reset"); }
    public void Reposition()
    {
        if (!IsMobileAR) { orbit = 25f; previewElevation = 32f; previewZoom = 1f; return; }
        placementGeneration++;
        if (graphRoot) { graphRoot.SetActive(false); Destroy(graphRoot); } graphRoot = null;
        if (anchor) anchors.TryRemoveAnchor(anchor); anchor = null;
        validSurface = false; labels.Clear(); PlacementStatus = "Scan another surface. Your commits are kept.";
        Narration.Play("Scan");
    }
    void Redraw()
    {
        if (graphVisuals) { graphVisuals.SetActive(false); Destroy(graphVisuals); }
        labels.Clear(); positions.Clear(); graphVisuals = new GameObject("Commit history");
        graphVisuals.transform.SetParent(graphRoot.transform, false);
        float width = Mathf.Max(0.65f, (Repository.Commits.Count - 1) * 0.13f);
        graphVisuals.transform.localScale = Vector3.one * Mathf.Min(1f, 1.05f / width);
        foreach (var c in Repository.Commits)
        {
            var pos = new Vector3((c.Id - 1) * 0.13f - (Repository.Commits.Count - 1) * 0.065f, 0.065f, c.Feature ? 0.16f : -0.10f);
            positions[c] = pos; var mat = c.Feature ? featureBranchMat : mainBranchMat;
            Shape(c.Label, commitNodePrefab, PrimitiveType.Sphere, pos, Vector3.one * 0.065f, mat);
            Label(c.Label, pos + Vector3.up * 0.075f, Color.white, 0.024f);
            foreach (var parent in c.Parents) Rail(positions[parent], pos, parent.Feature ? featureBranchMat : mat);
        }
        var headPos = positions[Repository.Head];
        head = Shape("HEAD", headPointerPrefab, PrimitiveType.Cube, headPos + Vector3.up * 0.12f, Vector3.one * 0.027f, headMat).transform;
        Label("HEAD", headPos + Vector3.up * 0.23f, new Color(1, 0.82f, 0.35f), 0.022f);
        Label("main", positions[Repository.Main] + new Vector3(0, 0, -0.08f), mainBranchMat.color, 0.025f);
        if (Repository.Feature != null) Label("feature/auth", positions[Repository.Feature] + new Vector3(0, 0, 0.09f), featureBranchMat.color, 0.025f);
        if (Repository.Conflict) Shape("Conflict", conflictMarkerPrefab, PrimitiveType.Cube, headPos + new Vector3(0.06f, 0.12f, 0.10f), Vector3.one * 0.045f, conflictMat);
        Rail(new Vector3(-width * 0.5f - 0.08f, 0.005f, -0.1f), new Vector3(width * 0.5f + 0.08f, 0.005f, -0.1f), railMat);
    }
    GameObject Shape(string name, GameObject prefab, PrimitiveType fallback, Vector3 pos, Vector3 size, Material mat)
    {
        var obj = prefab ? Instantiate(prefab, graphVisuals.transform) : GameObject.CreatePrimitive(fallback);
        obj.name = name; obj.transform.SetParent(graphVisuals.transform, false);
        obj.transform.localPosition = pos; obj.transform.localScale = size;
        foreach (var collider in obj.GetComponentsInChildren<Collider>()) Destroy(collider);
        foreach (var renderer in obj.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = mat;
        return obj;
    }
    GameObject Primitive(string name, PrimitiveType type, Transform parent, Material mat)
    {
        var obj = GameObject.CreatePrimitive(type); obj.name = name; obj.transform.SetParent(parent, false);
        obj.GetComponent<Renderer>().sharedMaterial = mat; Destroy(obj.GetComponent<Collider>()); return obj;
    }
    void Rail(Vector3 start, Vector3 end, Material mat)
    {
        var line = Primitive("Parent connection", PrimitiveType.Cylinder, graphVisuals.transform, mat);
        line.transform.localPosition = (start + end) * 0.5f;
        line.transform.localRotation = Quaternion.FromToRotation(Vector3.up, end - start);
        line.transform.localScale = new Vector3(0.009f, Vector3.Distance(start, end) * 0.5f, 0.009f);
    }
    void Label(string text, Vector3 pos, Color color, float height)
    {
        var obj = new GameObject(text + " label"); obj.transform.SetParent(graphVisuals.transform, false); obj.transform.localPosition = pos;
        var tmp = obj.AddComponent<TextMeshPro>(); tmp.text = text; tmp.fontSize = 10; tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center; tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(6, 1); obj.transform.localScale = Vector3.one * height; labels.Add(obj.transform);
    }
    Material MakeMaterial(Color color)
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.color = color; mat.SetFloat("_Smoothness", 0.45f);
        ownedMaterials.Add(mat); return mat;
    }
    void OnDestroy()
    {
        placementGeneration++;
        if (graphRoot) Destroy(graphRoot); if (reticle) Destroy(reticle); if (previewStage) Destroy(previewStage);
        foreach (var material in ownedMaterials) if (material) Destroy(material);
    }
}
