using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PanelKondisi : MonoBehaviour
{
    [Header("HP")]
    [SerializeField] Image isiBar;      // Bar_Fill
    [SerializeField] TMP_Text teksHP;   // Teks_HP
    [SerializeField] Color warnaAman = new Color(0.18f, 0.80f, 0.44f);
    [SerializeField] Color warnaWaspada = new Color(0.95f, 0.77f, 0.06f);
    [SerializeField] Color warnaBahaya = new Color(0.91f, 0.30f, 0.24f);

    [Header("Waktu")]
    [SerializeField] TMP_Text teksWaktu;
    [SerializeField] float batasMerah = 30f;
    [SerializeField] Color warnaWaktuNormal = Color.white;
    [SerializeField] Color warnaWaktuMerah = new Color(0.91f, 0.30f, 0.24f);

    IRunReadings pemain;
    IClassification klasifikasi;
    KondisiPemain kondisi;
    int detikTerakhir = -1;
    float hpTerakhir = -1f;

    void Start()
    {
        pemain = GetComponentInParent<IRunProvider>()?.Readings;
        if (pemain == null) { enabled = false; return; }
        klasifikasi = GetComponentInParent<IClassification>();
        kondisi = GetComponentInParent<KondisiPemain>();
    }

    void LateUpdate()
    {
        if (hpTerakhir != pemain.Nyawa)
        {
            hpTerakhir = pemain.Nyawa;
            SetHP(hpTerakhir, pemain.NyawaMaks);
        }

        int detik = Mathf.CeilToInt(pemain.SisaWaktu);
        if (detik != detikTerakhir)
        {
            detikTerakhir = detik;
            SetWaktu(detik);
        }
    }

    void OnGUI()
    {
        if (klasifikasi != null && klasifikasi.IsConnected)
        {
            PerformanceMonitor.GambarPanel(false, 18, $"Kondisi: {klasifikasi.State}",
                $"Prediksi: {klasifikasi.PredictedState}", $"Keyakinan: {klasifikasi.Confidence * 100f:0.0}%");
        }
        else
        {
            string lokal = kondisi.Sekarang == KondisiPemain.Kondisi.RaguRagu
                ? "Ragu-ragu" : kondisi.Sekarang.ToString();
            PerformanceMonitor.GambarPanel(false, 18, $"Kondisi lokal: {lokal}",
                "Menunggu hasil klasifikasi", "Keyakinan: --");
        }
    }

    void SetHP(float sekarang, float maks)
    {
        float rasio = maks > 0f ? Mathf.Clamp01(sekarang / maks) : 0f;
        isiBar.rectTransform.anchorMax = new Vector2(rasio, 1f);
        teksHP.text = $"HP  {Mathf.CeilToInt(sekarang)} / {Mathf.CeilToInt(maks)}";
        isiBar.color = rasio > 0.5f
            ? Color.Lerp(warnaWaspada, warnaAman, (rasio - 0.5f) / 0.5f)
            : Color.Lerp(warnaBahaya, warnaWaspada, rasio / 0.5f);
    }

    void SetWaktu(int detik)
    {
        teksWaktu.text = $"Waktu  {detik / 60:00}:{detik % 60:00}";
        teksWaktu.color = detik <= batasMerah ? warnaWaktuMerah : warnaWaktuNormal;
    }
}
