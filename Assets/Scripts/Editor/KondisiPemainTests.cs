using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Kondisi = KondisiPemain.Kondisi;

public class KondisiPemainTests
{
    private GameObject pemain;
    private KondisiPemain kondisi;

    [SetUp]
    public void SetUp()
    {
        pemain = new GameObject("Uji Kondisi");
        kondisi = pemain.AddComponent<KondisiPemain>();
        kondisi.turunSaatAman = 0f;
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(pemain);

    private void Jalankan(string metode) =>
        typeof(KondisiPemain).GetMethod(metode, BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(kondisi, null);

    [Test]
    public void TanpaKlienTetapMemakaiStresLokal()
    {
        Jalankan("Start");
        kondisi.TambahStres(35);
        Assert.AreEqual(Kondisi.RaguRagu, kondisi.Sekarang);
        kondisi.TambahStres(35);
        Assert.AreEqual(Kondisi.Panik, kondisi.Sekarang);
    }

    [Test]
    public void StatusResmiMengalahkanPrediksiDanStresSampaiKoneksiPutus()
    {
        var client = pemain.AddComponent<UdpTelemetryClient>();
        // Masukkan balasan tanpa membuka port UDP di Edit Mode.
        using var session = new TelemetryUdpSession();
        typeof(UdpTelemetryClient).GetField("session", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(client, session);
        Jalankan("Start");
        int perubahan = 0;
        kondisi.OnKondisiBerubah += _ => perubahan++;

        const string ragu = "{\"state\":\"Ragu-Ragu\",\"predicted_state\":\"Panik\",\"confidence\":0.99}";
        Assert.IsTrue(session.Accept(ragu, Time.unscaledTime));
        Jalankan("Update");
        Assert.AreEqual(Kondisi.RaguRagu, kondisi.Sekarang);
        kondisi.TambahStres(90);
        Assert.AreEqual(Kondisi.RaguRagu, kondisi.Sekarang);
        Assert.AreEqual(1, perubahan);

        Assert.IsTrue(session.Accept(ragu, Time.unscaledTime - 3f));
        Jalankan("Update");
        Assert.AreEqual(Kondisi.Panik, kondisi.Sekarang);
        Assert.IsTrue(session.Accept("{\"state\":\"Tenang\",\"predicted_state\":\"Panik\",\"confidence\":0.9}", Time.unscaledTime));
        Jalankan("Update");
        Assert.AreEqual(Kondisi.Tenang, kondisi.Sekarang);
        Assert.IsTrue(session.Accept("{\"state\":\"Panik\",\"predicted_state\":\"Tenang\",\"confidence\":0.9}", Time.unscaledTime));
        kondisi.TambahStres(-90);
        Assert.AreEqual(Kondisi.Panik, kondisi.Sekarang);
        Assert.AreEqual(4, perubahan);
    }
}
