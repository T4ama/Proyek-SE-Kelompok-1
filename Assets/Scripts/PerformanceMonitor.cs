using Unity.Profiling;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PerformanceMonitor : MonoBehaviour
{
    public bool showMonitor = true;
    public long triangleBudget = 120000;
    public int fontSize = 18;

#if ENABLE_INPUT_SYSTEM
    public Key toggleKey = Key.F3;
#else
    public KeyCode toggleKey = KeyCode.F3;
#endif

    private float deltaTime;
    private ProfilerRecorder trianglesRecorder;
    private GUIStyle labelStyle;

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
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
            showMonitor = !showMonitor;
#else
        if (Input.GetKeyDown(toggleKey))
            showMonitor = !showMonitor;
#endif
    }

    private void OnGUI()
    {
        if (!showMonitor)
            return;

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.normal.textColor = Color.white;
        }
        labelStyle.fontSize = fontSize;

        float frameTimeMs = deltaTime * 1000f;
        long triangles = trianglesRecorder.Valid ? trianglesRecorder.LastValue : 0;

        float x = Screen.width - 320f;
        GUI.Box(new Rect(x, 10, 310, 95), "");
        GUI.Label(new Rect(x + 10, 18, 290, 25), $"Waktu Bingkai: {frameTimeMs:0.00} ms", labelStyle);
        GUI.Label(new Rect(x + 10, 43, 290, 25), $"Segitiga: {triangles:N0} / {triangleBudget:N0}", labelStyle);
        GUI.Label(new Rect(x + 10, 68, 290, 25), $"Tekan {toggleKey} untuk tampil/sembunyi", labelStyle);
    }
}
