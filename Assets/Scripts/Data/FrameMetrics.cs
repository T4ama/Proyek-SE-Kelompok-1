using System;
using Unity.Profiling;

public sealed class FrameMetrics : IDisposable
{
    private ProfilerRecorder recorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
    public long Triangles => recorder.Valid ? recorder.LastValue : 0;
    public float Milliseconds { get; private set; }

    public void Sample(float seconds)
    {
        Milliseconds += (seconds * 1000f - Milliseconds) * 0.1f;
    }

    public void Dispose()
    {
        if (recorder.Valid) recorder.Dispose();
    }
}
