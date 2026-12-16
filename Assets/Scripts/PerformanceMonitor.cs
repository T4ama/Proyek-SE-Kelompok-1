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
    private static GUIStyle labelStyle;

    private void OnEnable()
    {
        if (gameObject.scene.name != "Simulation Room")
        {
            enabled = false;
            return;
        }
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

        float frameTimeMs = deltaTime * 1000f;
        long triangles = trianglesRecorder.Valid ? trianglesRecorder.LastValue : 0;
        GambarPanel(true, fontSize, $"Waktu Bingkai: {frameTimeMs:0.00} ms",
            $"Segitiga: {triangles:N0} / {triangleBudget:N0}", $"Tekan {toggleKey} untuk tampil/sembunyi");
    }

    public static void GambarPanel(bool kanan, int ukuran, string atas, string tengah, string bawah)
    {
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.normal.textColor = Color.white;
        }

        float skala = Mathf.Min(1f, Screen.width / 650f);
        labelStyle.fontSize = Mathf.RoundToInt(ukuran * skala);
        float x = kanan ? Screen.width - 320f * skala : 10f * skala;
        GUI.Box(new Rect(x, 10f, 310f * skala, 95f * skala), "");
        GUI.Label(new Rect(x + 10f * skala, 10f + 8f * skala, 290f * skala, 25f * skala), atas, labelStyle);
        GUI.Label(new Rect(x + 10f * skala, 10f + 33f * skala, 290f * skala, 25f * skala), tengah, labelStyle);
        GUI.Label(new Rect(x + 10f * skala, 10f + 58f * skala, 290f * skala, 25f * skala), bawah, labelStyle);
    }
}
