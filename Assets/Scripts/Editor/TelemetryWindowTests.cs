using NUnit.Framework;
using UnityEngine;

public class TelemetryWindowTests
{
    [TestCase(35, -35, 35, true)]
    [TestCase(-35, 35, -35, true)]
    [TestCase(60, 60, 60, false)]
    [TestCase(-90, 45, 45, false)]
    [TestCase(35, -34, 35, false)]
    public void DetectsOnlyThreeAlternatingHorizontalSweeps(int a, int b, int c, bool expected)
    {
        var window = new TelemetryWindow();
        foreach (int yaw in new[] {a, b, c})
            window.AddFrame(.5f, Vector3.zero, new Vector2(yaw, 60f));
        Assert.AreEqual(expected, window.HesitationLook);
        window.AddFrame(.5f, Vector3.zero, Vector2.zero);
        Assert.IsFalse(window.HesitationLook);
    }

    [Test]
    public void SweepsAccumulateAcrossFramesAndExpireOnTimeoutOrReset()
    {
        var window = new TelemetryWindow();
        foreach (float yaw in new[] {20f, 15f, -20f, -15f, 35f, 0f})
            window.AddFrame(.25f, Vector3.zero, new Vector2(yaw, 0));
        Assert.IsTrue(window.HesitationLook);
        window.Reset();
        window.AddFrame(.5f, Vector3.zero, new Vector2(-40, 0));
        Assert.IsFalse(window.HesitationLook);
        window.AddFrame(.6f, Vector3.zero, new Vector2(40, 0));
        window.AddFrame(.5f, Vector3.zero, new Vector2(-40, 0));
        Assert.IsFalse(window.HesitationLook);
    }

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
        Assert.That(window.AddFrame(0.1f, Vector3.zero, Vector2.zero).Value, Is.EqualTo((0f, 0f, 0, 0)));
    }

    [Test]
    public void RestartDropsPartialWindowAndPausedFrames()
    {
        var window = new TelemetryWindow();
        window.AddFrame(0.4f, Vector3.forward, new Vector2(80f, 20f));
        window.Reset();
        window.AddFrame(0f, Vector3.forward, new Vector2(90f, 0f));
        Assert.That(window.AddFrame(0.25f, Vector3.zero, Vector2.zero), Is.Null);
        Assert.That(window.AddFrame(0.25f, Vector3.zero, Vector2.zero).Value, Is.EqualTo((0f, 0f, 0, 0)));
    }

    [Test]
    public void CollisionCooldownIsPerObjectAndSurvivesWindowBoundary()
    {
        var window = new TelemetryWindow();
        var wall = EntityId.FromULong(1);
        var desk = EntityId.FromULong(2);
        window.RegisterCollision(wall, 0.4f);
        window.RegisterCollision(wall, 0.45f);
        window.RegisterCollision(desk, 0.45f);
        Assert.That(window.AddFrame(0.5f, Vector3.zero, Vector2.zero).Value.C, Is.EqualTo(2));

        window.RegisterCollision(wall, 0.51f);
        window.RegisterCollision(wall, 0.6f);
        Assert.That(window.AddFrame(0.5f, Vector3.zero, Vector2.zero).Value.C, Is.EqualTo(1));
        Assert.That(window.AddFrame(0.5f, Vector3.zero, Vector2.zero).Value.C, Is.Zero);
    }

    [TestCase(90f, 60f, 1)]
    [TestCase(-90f, -60f, 1)]
    [TestCase(90f, 59f, 0)]
    [TestCase(90f, -90f, 0)]
    [TestCase(-358f, 90f, 0)]
    public void TurnCanFinishInNextWindowWhileStanding(float first, float second, int expected)
    {
        var window = new TelemetryWindow();
        Assert.That(window.AddFrame(0.5f, Vector3.zero, new Vector2(first, 0f)).Value.R, Is.Zero);
        window.AddFrame(0.1f, Vector3.zero, new Vector2(second, 0f));
        Assert.That(window.AddFrame(0.4f, Vector3.zero, Vector2.zero).Value.R, Is.EqualTo(expected));
        Assert.That(window.AddFrame(0.5f, Vector3.zero, Vector2.zero).Value.R, Is.Zero);
    }

    [Test]
    public void PauseSeparatesTurnsAndNeitherPitchNorWalkingBackwardsCounts()
    {
        var window = new TelemetryWindow();
        window.AddFrame(0.15f, Vector3.forward, new Vector2(90f, 0f));
        window.AddFrame(0.2f, Vector3.back, new Vector2(0f, 160f));
        var sample = window.AddFrame(0.15f, Vector3.zero, new Vector2(90f, 0f));
        Assert.That(sample.Value.R, Is.Zero);
    }

    [Test]
    public void TwoSeparateUTurnsCountTwiceInOneWindow()
    {
        var window = new TelemetryWindow();
        window.AddFrame(0.25f, Vector3.forward, new Vector2(180f, 0f));
        var sample = window.AddFrame(0.25f, Vector3.back, new Vector2(-180f, 0f));
        Assert.That(sample.Value.R, Is.EqualTo(2));
    }

    [Test]
    public void RestartClearsCountsCooldownAndUnfinishedTurn()
    {
        var window = new TelemetryWindow();
        var wall = EntityId.FromULong(1);
        window.RegisterCollision(wall, 1f);
        window.AddFrame(0.1f, Vector3.zero, new Vector2(180f, 0f));
        window.AddFrame(0.1f, Vector3.zero, new Vector2(90f, 0f));
        window.Reset();
        window.RegisterCollision(wall, 1.1f);
        var sample = window.AddFrame(0.5f, Vector3.zero, new Vector2(90f, 0f));
        Assert.That(sample.Value, Is.EqualTo((0f, 180f, 1, 0)));
    }
}
