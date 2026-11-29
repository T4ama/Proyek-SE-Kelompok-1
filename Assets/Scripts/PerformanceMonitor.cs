using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PerformanceMonitor : MonoBehaviour
{
    [Header("Pengaturan Panel (Komponen 4.5)")]
    public bool showMonitor = true;
#if ENABLE_INPUT_SYSTEM
    public Key toggleKey = Key.F3;
#else
    public KeyCode toggleKey = KeyCode.F3;
#endif

    [Header("Parameter Wajib Kelompok 1")]
    public long triangleBudget = 120000; // Batas anggaran segitiga Kelompok 1
    public Color primaryTosca = new Color(0f, 0.663f, 0.616f); // Warna utama #00A99D
    public Color overBudgetColor = new Color(1f, 0.35f, 0.35f);

    [Header("Tampilan")]
    public int fontSize = 16;

    private float deltaTime;
    private ProfilerRecorder trianglesRecorder;
    private ProfilerRecorder batchesRecorder;
    private ProfilerRecorder setPassRecorder;

    private GUIStyle labelStyle;
    private GUIStyle statusStyle;

    private void OnEnable()
    {
        trianglesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        batchesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        setPassRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
    }

    private void OnDisable()
    {
        if (trianglesRecorder.Valid) trianglesRecorder.Dispose();
        if (batchesRecorder.Valid) batchesRecorder.Dispose();
        if (setPassRecorder.Valid) setPassRecorder.Dispose();
    }

    private void Update()
    {
        // Exponential moving average agar pembacaan ms & FPS stabil dibaca
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;

        // Toggle panel saat presentasi (default: F3)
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

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.normal.textColor = Color.white;
            statusStyle = new GUIStyle(GUI.skin.label);
            statusStyle.fontStyle = FontStyle.Bold;
        }

        labelStyle.fontSize = fontSize;
        statusStyle.fontSize = fontSize;

        float frameTimeMs = deltaTime * 1000f;
        float fps = deltaTime > 0f ? 1f / deltaTime : 0f;
        long triangles = GetTriangleCount();
        long batches = batchesRecorder.Valid ? batchesRecorder.LastValue : 0;
        long setPassCalls = setPassRecorder.Valid ? setPassRecorder.LastValue : 0;

        float budgetPercent = triangleBudget > 0 ? (triangles * 100f) / triangleBudget : 0f;
        bool withinBudget = triangles <= triangleBudget;
        statusStyle.normal.textColor = withinBudget ? primaryTosca : overBudgetColor;
        string budgetStatus = withinBudget ? "AMAN (Dalam Anggaran)" : "MELEBIHI ANGGARAN!";

        GUI.Box(new Rect(10, 10, 360, 160), "");

        GUI.Label(
            new Rect(20, 18, 340, 26),
            $"Waktu Bingkai: {frameTimeMs:0.00} ms ({fps:0.0} FPS)",
            labelStyle
        );

        GUI.Label(
            new Rect(20, 44, 340, 26),
            $"Segitiga: {triangles:N0} / {triangleBudget:N0} ({budgetPercent:0.1}%)",
            labelStyle
        );

        GUI.Label(
            new Rect(20, 70, 340, 26),
            $"Status: {budgetStatus}",
            statusStyle
        );

        GUI.Label(
            new Rect(20, 96, 340, 26),
            $"Batches: {batches:N0} | SetPass: {setPassCalls:N0}",
            labelStyle
        );

        GUI.Label(
            new Rect(20, 126, 340, 24),
            $"Tekan {toggleKey} untuk tampil/sembunyi",
            labelStyle
        );
    }

    private long GetTriangleCount()
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            return 0;

        if (trianglesRecorder.Valid && trianglesRecorder.LastValue > 0)
            return trianglesRecorder.LastValue;

#if UNITY_EDITOR
        return UnityEditor.UnityStats.triangles;
#else
        return trianglesRecorder.Valid ? trianglesRecorder.LastValue : 0;
#endif
    }
}
