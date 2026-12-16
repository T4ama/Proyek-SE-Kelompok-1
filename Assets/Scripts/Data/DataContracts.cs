using UnityEngine;

public interface IMotionSamples
{
    event System.Action<float, float, int, int> OnWindowSampled;
    void RecordCollision(EntityId id);
    void RecordFrame(Vector3 displacement, Vector2 lookDelta);
    void ResetWindow();
}

public interface IClassification
{
    bool IsConnected { get; }
    string State { get; }
    string PredictedState { get; }
    float Confidence { get; }
}

public interface IRunReadings
{
    float Nyawa { get; }
    float NyawaMaks { get; }
    float SisaWaktu { get; }
    bool TerkenaPanas { get; }
    bool Mati { get; }
    bool Selesai { get; }
}

public interface IRunProvider
{
    IRunReadings Readings { get; }
}
