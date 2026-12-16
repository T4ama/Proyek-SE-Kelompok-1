using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Kondisi = KondisiPemain.Kondisi;

public class KondisiPemainTests
{
    [Test]
    public void PrefabPemainMemakaiTelemetriDanKecepatanPlaytest()
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pemain.prefab");
        Assert.IsNotNull(prefab);
        Assert.IsTrue(prefab.GetComponent<TelemetryExtractor>().enabled);
        Assert.IsTrue(prefab.GetComponent<UdpTelemetryClient>().enabled);
        Assert.IsTrue(prefab.GetComponent<KondisiPemain>().enabled);
        var kontrol = new UnityEditor.SerializedObject(prefab.GetComponent<PemainDesktop>());
        float jalan = kontrol.FindProperty("kecepatan").floatValue;
        Assert.AreEqual(1.7f, jalan, 0.001f);
        Assert.AreEqual(2.6f, jalan * kontrol.FindProperty("pengaliLari").floatValue, 0.001f);
        Assert.AreEqual(1f, kontrol.FindProperty("pengaliPanik").floatValue);
        Assert.AreEqual(1f, kontrol.FindProperty("pengaliRagu").floatValue);
    }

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

    [TestCase(true, 0f, 30f)]
    [TestCase(false, .2f, 0f)]
    [TestCase(false, .5f, 5f)]
    [TestCase(true, .5f, 35f)]
    public void StresPaparanMengikutiNyawaYangHilang(bool panas, float asap, float total)
    {
        var kontrol = pemain.AddComponent<PemainDesktop>();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(PemainDesktop).GetField("kondisi", flags).SetValue(kontrol, kondisi);
        typeof(PemainDesktop).GetMethod("Awake", flags).Invoke(kontrol, null);
        var paparan = typeof(PemainDesktop).GetMethod("TerapkanPaparan", flags);
        Assert.IsNotNull(paparan);
        for (int i = 0; i < 4; i++)
            paparan.Invoke(kontrol, new object[] { panas, asap, .25f });
        Assert.AreEqual(total, kontrol.NyawaMaks - kontrol.Nyawa, .001f);
        Assert.AreEqual(total, kondisi.stres, .001f);
    }

    void KirimBenturan(int jumlah)
    {
        var sensor = pemain.GetComponent<TelemetryExtractor>();
        var eventField = typeof(TelemetryExtractor).GetField("OnWindowSampled",
            BindingFlags.Instance | BindingFlags.NonPublic);
        (eventField.GetValue(sensor) as System.Action<float, float, int, int>)?.Invoke(0, 0, jumlah, 0);
    }

    [Test]
    public void BenturanDihitungSekaliDanBerhentiSaatKomponenNonaktif()
    {
        pemain.AddComponent<TelemetryExtractor>();
        Jalankan("OnEnable");
        KirimBenturan(2);
        Assert.AreEqual(10f, kondisi.stres);
        Jalankan("OnDisable");
        KirimBenturan(2);
        Assert.AreEqual(10f, kondisi.stres);
        Jalankan("OnEnable");
        KirimBenturan(5);
        Assert.AreEqual(Kondisi.RaguRagu, kondisi.Sekarang);
        KirimBenturan(7);
        Assert.AreEqual(Kondisi.Panik, kondisi.Sekarang);
        KirimBenturan(8);
        Assert.AreEqual(100f, kondisi.stres);
        Jalankan("OnDisable");
    }

    [Test]
    public void StresHanyaTurunSaatAmanDanTidakMenjadiNegatif()
    {
        kondisi.turunSaatAman = 5f;
        var akhir = typeof(KondisiPemain).GetMethod("AkhiriFrame",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(akhir);
        kondisi.TambahStres(35f);
        akhir.Invoke(kondisi, new object[] { 1f });
        Assert.AreEqual(35f, kondisi.stres);
        akhir.Invoke(kondisi, new object[] { 1f });
        Assert.AreEqual(30f, kondisi.stres);
        Assert.AreEqual(Kondisi.Tenang, kondisi.Sekarang);
        akhir.Invoke(kondisi, new object[] { 10f });
        Assert.AreEqual(0f, kondisi.stres);
    }

    [Test]
    public void TanpaKlienTetapMemakaiStresLokal()
    {
        Jalankan("Start");
        kondisi.TambahStres(35);
        Assert.AreEqual(Kondisi.RaguRagu, kondisi.Sekarang);
        kondisi.TambahStres(35);
        Assert.AreEqual(Kondisi.Panik, kondisi.Sekarang);
        kondisi.ResetKondisi();
        Assert.AreEqual(Kondisi.Tenang, kondisi.Sekarang);
        Assert.AreEqual(0f, kondisi.stres);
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
        Jalankan("LateUpdate");
        Assert.AreEqual(Kondisi.RaguRagu, kondisi.Sekarang);
        Jalankan("OnEnable");
        for (int i = 0; i < 9; i++) KirimBenturan(2);
        Assert.AreEqual(90f, kondisi.stres);
        Assert.AreEqual(Kondisi.RaguRagu, kondisi.Sekarang);
        Assert.AreEqual(1, perubahan);

        Assert.IsTrue(session.Accept(ragu, Time.unscaledTime - 3f));
        Jalankan("LateUpdate");
        Assert.AreEqual(Kondisi.Panik, kondisi.Sekarang);
        Assert.IsTrue(session.Accept("{\"state\":\"Tenang\",\"predicted_state\":\"Panik\",\"confidence\":0.9}", Time.unscaledTime));
        Jalankan("LateUpdate");
        Assert.AreEqual(Kondisi.Tenang, kondisi.Sekarang);
        Assert.IsTrue(session.Accept("{\"state\":\"Panik\",\"predicted_state\":\"Tenang\",\"confidence\":0.9}", Time.unscaledTime));
        kondisi.TambahStres(-90);
        Assert.AreEqual(Kondisi.Panik, kondisi.Sekarang);
        Assert.AreEqual(4, perubahan);
        Jalankan("OnDisable");
    }
}
