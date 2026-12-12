using UnityEngine;

[DisallowMultipleComponent]
public sealed class TelemetryExtractor : MonoBehaviour
{
    private readonly TelemetryWindow window = new TelemetryWindow();

    public event System.Action<float, float> OnWindowSampled;

    public void RecordFrame(Vector3 displacement, Vector2 lookDelta)
    {
        if (!isActiveAndEnabled) return;

        var sample = window.AddFrame(Time.deltaTime, displacement, lookDelta);
        if (!sample.HasValue) return;

        var (v, omega) = sample.Value;
#if UNITY_EDITOR
        Debug.Log($"[AI] v={v:F2} m/s | omega={omega:F2} °/s", this);
#endif
        OnWindowSampled?.Invoke(v, omega);
    }

    public void ResetWindow() => window.Reset();
    private void OnDisable() => ResetWindow();
}

public sealed class TelemetryWindow
{
    private const float WindowSeconds = 0.5f;
    private float elapsed;
    private float distance;
    private float angle;

    public (float v, float omega)? AddFrame(float dt, Vector3 displacement, Vector2 lookDelta)
    {
        if (dt <= 0f) return null;

        displacement.y = 0f;
        distance += displacement.magnitude;
        angle += Mathf.Abs(Mathf.DeltaAngle(0f, lookDelta.x)) + Mathf.Abs(lookDelta.y);
        elapsed += dt;
        if (elapsed < WindowSeconds) return null;

        var sample = (distance / elapsed, angle / elapsed);
        Reset();
        return sample;
    }

    public void Reset()
    {
        elapsed = distance = angle = 0f;
    }
}
