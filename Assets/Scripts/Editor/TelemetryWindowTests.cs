using NUnit.Framework;
using UnityEngine;

public class TelemetryWindowTests
{
    [TestCase(0f, 0f)]
    [TestCase(0.85f, 1.7f)]
    [TestCase(1.3f, 2.6f)]
    public void UsesActualHorizontalDistanceOnly(float distance, float expectedSpeed)
    {
        var window = new TelemetryWindow();
        var sample = window.AddFrame(0.5f, new Vector3(0f, -2f, distance), Vector2.zero);
        Assert.That(sample.Value.v, Is.EqualTo(expectedSpeed).Within(0.0001f));
        Assert.That(sample.Value.omega, Is.Zero);
    }

    [Test]
    public void CountsBothDirectionsAndDividesByActualElapsedTime()
    {
        var window = new TelemetryWindow();
        Assert.That(window.AddFrame(0.2f, new Vector3(0.3f, 0f, 0.4f), new Vector2(-358f, 10f)), Is.Null);
        var sample = window.AddFrame(0.4f, new Vector3(-0.3f, 0f, -0.4f), new Vector2(-2f, -10f));
        Assert.That(sample.Value.v, Is.EqualTo(1f / 0.6f).Within(0.0001f));
        Assert.That(sample.Value.omega, Is.EqualTo(40f).Within(0.0001f));
        Assert.That(window.AddFrame(0.4f, Vector3.zero, Vector2.zero), Is.Null);
        Assert.That(window.AddFrame(0.1f, Vector3.zero, Vector2.zero).Value, Is.EqualTo((0f, 0f)));
    }

    [Test]
    public void RestartDropsPartialWindowAndPausedFrames()
    {
        var window = new TelemetryWindow();
        window.AddFrame(0.4f, Vector3.forward, new Vector2(80f, 20f));
        window.Reset();
        window.AddFrame(0f, Vector3.forward, new Vector2(90f, 0f));
        Assert.That(window.AddFrame(0.25f, Vector3.zero, Vector2.zero), Is.Null);
        Assert.That(window.AddFrame(0.25f, Vector3.zero, Vector2.zero).Value, Is.EqualTo((0f, 0f)));
    }
}
