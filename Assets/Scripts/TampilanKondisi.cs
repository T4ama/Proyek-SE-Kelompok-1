using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Mengubah tampilan layar sesuai kondisi pemain dari KondisiPemain.
public class TampilanKondisi : MonoBehaviour
{
    [SerializeField] KondisiPemain kondisi;   // seret objek Pemain
    [SerializeField] Image lapisanWarna;      // Lapisan_Warna
    [SerializeField] TMP_Text labelKondisi;   // Label_Kondisi
    [SerializeField] float kecepatanTransisi = 3f; // perpindahan warna halus

    Color warnaTujuan = Color.clear;
    bool berdenyut;   // true saat Panik

    // Daftar ke event sebelum Start apa pun berjalan
    void OnEnable()  { kondisi.OnKondisiBerubah += Ganti; }
    void OnDisable() { kondisi.OnKondisiBerubah -= Ganti; }

    void Start()
    {
        // Paksa lapisan warna menutupi seluruh layar, apa pun ukuran layarnya
        RectTransform r = lapisanWarna.rectTransform;
        r.anchorMin = Vector2.zero;   // pojok kiri bawah
        r.anchorMax = Vector2.one;    // pojok kanan atas
        r.offsetMin = Vector2.zero;   // tanpa jarak pinggir
        r.offsetMax = Vector2.zero;

        // Tampilkan kondisi awal
        Ganti(kondisi.Sekarang);
    }

    // Dipanggil otomatis setiap kondisi berubah
    void Ganti(KondisiPemain.Kondisi k)
    {
        berdenyut = false;
        switch (k)
        {
            case KondisiPemain.Kondisi.Tenang:
                warnaTujuan = new Color(0f, 0.66f, 0.62f, 0f);     // bening
                labelKondisi.text = "Tenang";
                labelKondisi.color = new Color(0f, 0.66f, 0.62f);  // #00A99D
                break;
            case KondisiPemain.Kondisi.RaguRagu:
                warnaTujuan = new Color(1f, 0.8f, 0f, 0.15f);      // kuning tipis
                labelKondisi.text = "Ragu-ragu";
                labelKondisi.color = new Color(1f, 0.8f, 0f);
                break;
            case KondisiPemain.Kondisi.Panik:
                warnaTujuan = new Color(0.9f, 0.1f, 0.1f, 0.3f);   // merah
                labelKondisi.text = "PANIK";
                labelKondisi.color = new Color(1f, 0.25f, 0.25f);
                berdenyut = true;
                break;
        }
    }

    void Update()
    {
        Color c = warnaTujuan;
        // Saat panik, transparansi naik-turun agar terasa berdenyut
        if (berdenyut) c.a *= 0.6f + 0.4f * Mathf.Sin(Time.time * 6f);
        lapisanWarna.color = Color.Lerp(lapisanWarna.color, c, kecepatanTransisi * Time.deltaTime);
    }
}