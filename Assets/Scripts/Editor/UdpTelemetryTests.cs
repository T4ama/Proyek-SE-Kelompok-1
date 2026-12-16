using System.Globalization;
using System.Text;
using NUnit.Framework;

public class UdpTelemetryTests
{
    [Test]
    public void RestartClearsPredictionAndRejectsRepliesFromPreviousRun()
    {
        using var session = new TelemetryUdpSession();
        session.BeginRun();
        var packet = Newtonsoft.Json.Linq.JObject.Parse(Encoding.UTF8.GetString(session.Encode(1, 2, 3, 4)));
        long id = (long)packet["run_id"];
        Assert.Greater(id, 0L);
        string reply = "{\"state\":\"Panik\",\"predicted_state\":\"Panik\",\"confidence\":1,\"run_id\":" + id + "}";
        Assert.IsTrue(session.Accept(reply, 1));
        session.BeginRun();
        Assert.IsFalse(session.IsConnected(1));
        Assert.IsNull(session.State);
        Assert.IsNull(session.PredictedState);
        Assert.AreEqual(0f, session.Confidence);
        Assert.IsFalse(session.Accept(reply, 2));
        var next = Newtonsoft.Json.Linq.JObject.Parse(Encoding.UTF8.GetString(session.Encode(1, 2, 3, 4)));
        long newId = (long)next["run_id"];
        Assert.Greater(newId, id);
        Assert.IsTrue(session.Accept(reply.Replace(id.ToString(), newId.ToString()), 2));
    }

    [Test]
    [SetCulture("id-ID")]
    public void EncodesFourFeaturesInProtocolOrder()
    {
        using var session = new TelemetryUdpSession();
        var bytes = session.Encode(1.7f, 55.5f, 2, 1, true);
        Assert.That(Encoding.UTF8.GetString(bytes), Is.EqualTo("{\"features\":[1.7000,55.5000,2,1],\"hesitation_look\":true}"));
    }

    [Test]
    public void KeepsOfficialStateSeparateFromPredictionAndExpiresStaleReply()
    {
        var session = new TelemetryUdpSession();
        Assert.That(session.Accept("{\"state\":\"Tenang\",\"predicted_state\":\"Ragu-Ragu\",\"confidence\":0.99}", 1f), Is.True);
        Assert.That(session.State, Is.EqualTo("Tenang"));
        Assert.That(session.PredictedState, Is.EqualTo("Ragu-Ragu"));
        Assert.That(session.Confidence, Is.EqualTo(0.99f));
        Assert.That(session.Accept("{}", 3f), Is.False);
        Assert.That(session.IsConnected(3.4f), Is.True);
        Assert.That(session.IsConnected(3.6f), Is.False);
    }

    [TestCase("invalid")]
    [TestCase("{\"state\":\"Tenang\",\"predicted_state\":\"Panik\"}")]
    [TestCase("{\"state\":\"Tenang\",\"predicted_state\":\"Panik\",\"confidence\":1.1}")]
    [TestCase("{\"state\":\"Tenang\",\"predicted_state\":\"Panik\",\"confidence\":NaN}")]
    [TestCase("{\"state\":\"Tenang\",\"predicted_state\":\"Panik\",\"confidence\":\"0.8\"}")]
    [TestCase("{\"state\":\"Tenang\",\"predicted_state\":\"Lain\",\"confidence\":0.8}")]
    public void RejectsInvalidResponse(string json)
    {
        var session = new TelemetryUdpSession();
        Assert.That(session.Accept(json, 1f), Is.False);
        Assert.That(session.IsConnected(1f), Is.False);
    }
}
