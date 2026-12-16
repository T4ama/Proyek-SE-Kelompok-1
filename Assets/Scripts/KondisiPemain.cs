using UnityEngine;
using System;

// Menyimpan kondisi mental pemain: Tenang, RaguRagu, Panik.
// Script lain (gerak, panel info, efek layar) cukup "mendengarkan" OnKondisiBerubah.
public class KondisiPemain : MonoBehaviour
{
    public enum Kondisi { Tenang, RaguRagu, Panik }

    [Tooltip("Kondisi saat simulasi dimulai")]
    public Kondisi kondisiAwal = Kondisi.Tenang;

    [Header("Ambang tingkat stres (0-100)")]
    public float batasRagu = 35f;   // stres >= ini -> Ragu-ragu
    public float batasPanik = 70f;  // stres >= ini -> Panik

    [Header("Stres turun per detik saat aman")]
    public float turunSaatAman = 5f;

    [Range(0, 100)] public float stres; // bisa digeser di Inspector untuk tes

    public Kondisi Sekarang { get; private set; }
    public event Action<Kondisi> OnKondisiBerubah;
    private UdpTelemetryClient klienAI;

    void Start()
    {
        klienAI = GetComponent<UdpTelemetryClient>();
        ResetKondisi();
    }

    public void ResetKondisi()
    {
        // Atur stres awal sesuai kondisi awal yang dipilih
        if (kondisiAwal == Kondisi.Panik) stres = batasPanik;
        else if (kondisiAwal == Kondisi.RaguRagu) stres = batasRagu;
        else stres = 0f;
        Perbarui(true);
    }

    void Update()
    {
        // Kalau tidak ada pemicu (api dekat, barang jatuh), stres pelan-pelan turun
        stres = Mathf.Max(0f, stres - turunSaatAman * Time.deltaTime);
        Perbarui(false);
    }

    // Dipanggil script lain, contoh dari trigger api: kondisi.TambahStres(20);
    public void TambahStres(float jumlah)
    {
        stres = Mathf.Clamp(stres + jumlah, 0f, 100f);
        Perbarui(false);
    }

    // State menjadi null saat koneksi putus. Stres lokal tetap dihitung sebagai cadangan.
    void Perbarui(bool paksa)
    {
        string statusAI = klienAI != null ? klienAI.State : null;
        Kondisi baru = statusAI switch
        {
            "Tenang" => Kondisi.Tenang,
            "Ragu-Ragu" => Kondisi.RaguRagu,
            "Panik" => Kondisi.Panik,
            _ when stres >= batasPanik => Kondisi.Panik,
            _ when stres >= batasRagu => Kondisi.RaguRagu,
            _ => Kondisi.Tenang
        };
        if (paksa || baru != Sekarang)
        {
            Sekarang = baru;
            OnKondisiBerubah?.Invoke(baru);
        }
    }
}
