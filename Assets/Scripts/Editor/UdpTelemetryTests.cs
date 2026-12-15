using System.Globalization;
using System.Text;
using NUnit.Framework;

public class UdpTelemetryTests
{
    [Test]
    [SetCulture("id-ID")]
    public void EncodesFourFeaturesInProtocolOrder()
    {
        var bytes = TelemetryUdpSession.Encode(1.7f, 55.5f, 2, 1);
        Assert.That(Encoding.UTF8.GetString(bytes), Is.EqualTo("{\"features\":[1.7000,55.5000,2,1]}"));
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
