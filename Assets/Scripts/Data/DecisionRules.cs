using UnityEngine;

public static class DecisionRules
{
    // Kode numerik mengikuti kontrak tiga kelas.
    public static int Select(string state, float level, float middle, float upper) =>
        state switch
        {
            "Tenang" => 0,
            "Ragu-Ragu" => 1,
            "Panik" => 2,
            _ when level >= upper => 2,
            _ when level >= middle => 1,
            _ => 0
        };

    public static bool SamplePercent(int probability) =>
        Random.Range(0, 100) < Mathf.Clamp(probability, 0, 100);

    public static float VisualAngle(float extent, float distance) =>
        2f * Mathf.Atan(extent / (2f * distance)) * Mathf.Rad2Deg;
}
