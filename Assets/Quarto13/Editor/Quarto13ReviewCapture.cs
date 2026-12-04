using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
internal static class Quarto13ReviewCapture
{
    private const int Fps = 16;
    private const string SessionKey = "Quarto13.ReviewCapture";
    private static readonly string DirectoryPath = Path.GetFullPath("../../work/quarto13-capture");
    private static readonly string Request = Path.Combine(DirectoryPath, "run.request");
    private static readonly string Status = Path.Combine(DirectoryPath, "status.txt");
    private static readonly MethodInfo Interact = typeof(VRGazeInteractor).GetMethod("Interact",
        BindingFlags.Instance | BindingFlags.NonPublic);
    private static VRGazeInteractor flow;
    private static Camera camera;
    private static RenderTexture target;
    private static Texture2D pixels;
    private static Quaternion startRotation;
    private static VRTeleportPoint arrow;
    private static DoorInteractable door;
    private static int frame, lastUnityFrame, stage, stageStart;

    static Quarto13ReviewCapture() => EditorApplication.update += Update;

    private static void Update()
    {
        if (Application.isBatchMode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer) return;
        if (EditorApplication.isPlaying && SessionState.GetBool(SessionKey, false))
        {
            try { Capture(); }
            catch (Exception exception) { Finish(exception.ToString()); }
            return;
        }
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(index => SceneManager.GetSceneAt(index).isDirty))
        {
            Report("Waiting for the open scene to be saved.");
            return;
        }
        File.Delete(Request);
        try
        {
            Report("Building APK.");
            Quarto13Android.BuildApk();
            Report("APK built. Starting preview.");
        }
        catch (Exception exception) { Report("Build error: " + exception); }
        EditorSceneManager.OpenScene(Quarto13Scene.ScenePath);
        SessionState.SetBool(SessionKey, true);
        EditorApplication.EnterPlaymode();
    }

    private static void Capture()
    {
        if (camera == null)
        {
            flow = UnityEngine.Object.FindFirstObjectByType<VRGazeInteractor>();
            if (flow == null) return;
            camera = flow.GetComponent<Camera>();
            foreach (var item in camera.GetComponents<MonoBehaviour>())
                if (item.GetType().Name == "TrackedPoseDriver") item.enabled = false;
            startRotation = camera.transform.rotation;
            target = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);
            pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            Time.captureFramerate = Fps;
        }
        if (Time.frameCount == lastUnityFrame) return;
        lastUnityFrame = Time.frameCount;
        float elapsed = (frame - stageStart) / (float)Fps;
        var aim = camera.transform;
        switch (stage)
        {
            case 0:
                if (elapsed > 1)
                {
                    var bellTarget = flow.bell.GetComponentInChildren<Collider>();
                    Aim(bellTarget.bounds.center, elapsed - 1);
                    if (elapsed > 2.65f) { Click(); Next(); }
                }
                break;
            case 1:
                aim.rotation = Quaternion.Slerp(aim.rotation, startRotation, .12f);
                if (flow.State == VRGazeInteractor.Phase.Corredor) Next();
                break;
            case 2:
                if (elapsed > 2.35f)
                {
                    arrow = UnityEngine.Object.FindFirstObjectByType<VRTeleportPoint>();
                    door = arrow.destinationDoor;
                    Aim(arrow.transform.position, elapsed - 2.35f);
                    if (elapsed > 3.35f) { Click(); Next(); }
                }
                break;
            case 3:
                if (elapsed > 1.6f)
                {
                    Aim(door.target.bounds.center + Vector3.up * .18f, elapsed - 1.6f);
                    if (elapsed > 2.75f) { Click(); Next(); }
                }
                break;
            case 4:
                if (elapsed > 4f)
                {
                    if (!door.IsOpen) throw new InvalidOperationException("The demo did not open the first door.");
                    Finish("Capture complete: " + frame + " frames.");
                    return;
                }
                break;
        }
        if (frame > 25 * Fps) throw new TimeoutException("The demo did not complete the planned route.");

        camera.SubmitRenderRequest(new UniversalRenderPipeline.SingleCameraRequest { destination = target });
        var previous = RenderTexture.active;
        RenderTexture.active = target;
        try { pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false); }
        finally { RenderTexture.active = previous; }
        File.WriteAllBytes(Path.Combine(DirectoryPath, $"frame-{frame++:0000}.jpg"), pixels.EncodeToJPG(84));
    }

    private static void Aim(Vector3 point, float time)
    {
        var current = camera.transform;
        current.rotation = Quaternion.Slerp(startRotation, Quaternion.LookRotation(point - current.position),
            Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / .8f)));
    }

    private static void Click()
    {
        Physics.SyncTransforms();
        Interact.Invoke(flow, null);
    }

    private static void Next()
    {
        stage++;
        stageStart = frame;
        startRotation = stage == 1 ? Quaternion.identity : camera.transform.rotation;
    }

    private static void Finish(string message)
    {
        Time.captureFramerate = 0;
        if (target != null) { target.Release(); UnityEngine.Object.DestroyImmediate(target); }
        if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
        SessionState.SetBool(SessionKey, false);
        Report(message);
        EditorApplication.ExitPlaymode();
    }

    private static void Report(string message) => File.WriteAllText(Status, message);
}
