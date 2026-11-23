using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PerformanceMonitor : MonoBehaviour
{
    [Header("Performance Settings")]
    public bool showMonitor = true;
#if ENABLE_INPUT_SYSTEM
    public Key toggleKey = Key.F3;
#else
    public KeyCode toggleKey = KeyCode.F3;
#endif

    [Header("Display Settings")]
    public int fontSize = 18;

    private float deltaTime;
    private ProfilerRecorder trianglesRecorder;

    private void OnEnable()
    {
        trianglesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
    }

    private void OnDisable()
    {
        if (trianglesRecorder.Valid)
            trianglesRecorder.Dispose();
    }

    private void Update()
    {
        // Menghitung frame time dengan smoothing
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;

        // Toggle panel menggunakan tombol toggleKey (default: F3)
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            showMonitor = !showMonitor;
        }
#else
        if (Input.GetKeyDown(toggleKey))
        {
            showMonitor = !showMonitor;
        }
#endif
    }

    private void OnGUI()
    {
        if (!showMonitor)
            return;

        float frameTime = deltaTime * 1000f;
        float fps = deltaTime > 0f ? 1f / deltaTime : 0f;

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = fontSize;
        style.normal.textColor = Color.white;

        // Background panel
        GUI.Box(new Rect(10, 10, 250, 110), "");

        // FPS
        GUI.Label(
            new Rect(20, 20, 230, 25),
            $"FPS: {fps:0.0}",
            style
        );

        // Frame time
        GUI.Label(
            new Rect(20, 45, 230, 25),
            $"Frame Time: {frameTime:0.00} ms",
            style
        );

        // Triangle count
        GUI.Label(
            new Rect(20, 70, 230, 25),
            $"Triangles: {GetTriangleCount():N0}",
            style
        );

        GUI.Label(
            new Rect(20, 95, 230, 25),
            $"Press {toggleKey} to toggle",
            style
        );
    }

    private long GetTriangleCount()
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            return 0;

        if (trianglesRecorder.Valid)
            return trianglesRecorder.LastValue;

#if UNITY_EDITOR
        return UnityEditor.UnityStats.triangles;
#else
        return 0;
#endif
    }
}
