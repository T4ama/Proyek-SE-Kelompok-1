using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TelemetryExtractor : MonoBehaviour
{
    private readonly TelemetryWindow window = new TelemetryWindow();

    public event System.Action<float, float, int, int> OnWindowSampled;
    public bool HesitationLook => window.HesitationLook;

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!isActiveAndEnabled || hit.normal.y > 0.65f) return;

        var obstacle = hit.gameObject;
        // Simulation Room belum memakai tag Wall, Desk, dan Debris dari prototipe.
        if (obstacle.tag is "Wall" or "Desk" or "Debris" ||
            obstacle.name == "Meja_Papan" ||
            obstacle.transform.parent?.name is "Walls_Dalam" or "Walls_Luar" or "Tumpukan")
        {
            window.RegisterCollision(obstacle.GetEntityId(), Time.time);
        }
    }

    public void RecordFrame(Vector3 displacement, Vector2 lookDelta)
    {
        if (!isActiveAndEnabled) return;

        var sample = window.AddFrame(Time.deltaTime, displacement, lookDelta);
        if (!sample.HasValue) return;

        var (v, omega, C, R) = sample.Value;
        OnWindowSampled?.Invoke(v, omega, C, R);
    }

    public void ResetWindow() => window.Reset();
    private void OnDisable() => ResetWindow();
}

public sealed class TelemetryWindow
{
    private const float WindowSeconds = 0.5f;
    private const float CollisionCooldown = 0.2f;
    private const float TurnThreshold = 150f;
    private const float TurnIdleGap = 0.2f;
    private const float SweepAngle = 35f;
    private const double SweepDuration = 1.5;
    private readonly Queue<double> sweepStarts = new Queue<double>(3);
    private double clock, lowTime, highTime;
    private float lookYaw, low, high;
    private int sweepDirection;
    private bool patternFound;
    public bool HesitationLook { get; private set; }
    private readonly Dictionary<EntityId, float> nextCollisionAt = new Dictionary<EntityId, float>();
    private float elapsed;
    private float distance;
    private float angle;
    private int collisions;
    private int reversals;
    private float yaw, minYaw, maxYaw, idleTime;

    public void RegisterCollision(EntityId objectId, float now)
    {
        if (nextCollisionAt.TryGetValue(objectId, out float next) && now < next) return;
        nextCollisionAt[objectId] = now + CollisionCooldown;
        collisions++;
    }

    public (float v, float omega, int C, int R)? AddFrame(float dt, Vector3 displacement, Vector2 lookDelta)
    {
        if (dt <= 0f) return null;

        displacement.y = 0f;
        distance += displacement.magnitude;
        float deltaYaw = Mathf.DeltaAngle(0f, lookDelta.x);
        angle += Mathf.Abs(deltaYaw) + Mathf.Abs(lookDelta.y);
        TrackTurn(deltaYaw, dt);
        TrackLook(deltaYaw, dt);
        elapsed += dt;
        if (elapsed < WindowSeconds) return null;

        var sample = (distance / elapsed, angle / elapsed, collisions, reversals);
        HesitationLook = patternFound;
        patternFound = false;
        // Jeda benturan dan putaran yang belum selesai bisa melewati batas sampel.
        ClearSample();
        return sample;
    }

    private void TrackLook(float deltaYaw, float dt)
    {
        clock += dt;
        lookYaw += deltaYaw;
        if (lookYaw <= low) { low = lookYaw; lowTime = clock; }
        if (lookYaw >= high) { high = lookYaw; highTime = clock; }

        // Satu gerakan panjang searah hanya dihitung sekali.
        if (sweepDirection <= 0 && lookYaw - low >= SweepAngle)
            sweepDirection = 1;
        else if (sweepDirection >= 0 && high - lookYaw >= SweepAngle)
            sweepDirection = -1;
        else return;

        sweepStarts.Enqueue(sweepDirection > 0 ? lowTime : highTime);
        low = high = lookYaw;
        lowTime = highTime = clock;
        while (sweepStarts.Count > 0 && clock - sweepStarts.Peek() > SweepDuration)
            sweepStarts.Dequeue();
        if (sweepStarts.Count == 3)
        {
            patternFound = true;
            sweepStarts.Dequeue();
        }
    }

    private void TrackTurn(float deltaYaw, float dt)
    {
        if (Mathf.Approximately(deltaYaw, 0f))
        {
            idleTime += dt;
            if (idleTime >= TurnIdleGap) ResetTurn();
            return;
        }

        idleTime = 0f;
        yaw += deltaYaw;
        minYaw = Mathf.Min(minYaw, yaw);
        maxYaw = Mathf.Max(maxYaw, yaw);
        if (maxYaw - minYaw < TurnThreshold) return;

        reversals++;
        ResetTurn();
    }

    private void ResetTurn() => yaw = minYaw = maxYaw = idleTime = 0f;

    private void ClearSample()
    {
        elapsed = distance = angle = 0f;
        collisions = reversals = 0;
    }

    public void Reset()
    {
        ClearSample();
        ResetTurn();
        nextCollisionAt.Clear();
        sweepStarts.Clear();
        clock = lowTime = highTime = 0;
        lookYaw = low = high = 0f;
        sweepDirection = 0;
        HesitationLook = patternFound = false;
    }
}
