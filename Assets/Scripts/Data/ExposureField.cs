using System.Collections.Generic;
using UnityEngine;

public interface IRegion
{
    bool Contains(Vector3 position);
    float Density(Vector3 position);
}

public static class ExposureField
{
    static readonly HashSet<IRegion> regions = new HashSet<IRegion>();
    public static bool Active => regions.Count > 0;
    public static void Register(IRegion region) => regions.Add(region);
    public static void Remove(IRegion region) => regions.Remove(region);

    public static bool Contains(Vector3 position)
    {
        foreach (var region in regions)
            if (region.Contains(position)) return true;
        return false;
    }

    public static float Density(Vector3 position)
    {
        float peak = 0f;
        foreach (var region in regions)
            peak = Mathf.Max(peak, region.Density(position));
        return peak;
    }
}
