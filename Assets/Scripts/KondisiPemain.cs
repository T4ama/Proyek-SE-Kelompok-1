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
    private TelemetryExtractor telemetri;
    private const float StresPerBenturan = 5f;
    private bool adaPemicu;

    void OnEnable()
    {
        if (TryGetComponent(out telemetri))
            telemetri.OnWindowSampled += CatatBenturan;
    }

    void OnDisable()
    {
        if (telemetri != null)
            telemetri.OnWindowSampled -= CatatBenturan;
    }

    void CatatBenturan(float v, float omega, int jumlah, int putaran)
    {
        if (jumlah > 0) TambahStres(jumlah * StresPerBenturan);
    }

    void Start()
    {
        klienAI = GetComponent<UdpTelemetryClient>();
        ResetKondisi();
    }

    public void ResetKondisi()
    {
        adaPemicu = false;
        // Atur stres awal sesuai kondisi awal yang dipilih
        if (kondisiAwal == Kondisi.Panik) stres = batasPanik;
        else if (kondisiAwal == Kondisi.RaguRagu) stres = batasRagu;
        else stres = 0f;
        Perbarui(true);
    }

    // Tunggu semua pemicu dari Update pemain sebelum memulihkan stres.
    void LateUpdate() => AkhiriFrame(Time.deltaTime);

    void AkhiriFrame(float durasi)
    {
        if (!adaPemicu) stres = Mathf.Max(0f, stres - turunSaatAman * durasi);
        adaPemicu = false;
        Perbarui(false);
    }

    public void TambahStres(float jumlah)
    {
        if (jumlah > 0f) adaPemicu = true;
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
