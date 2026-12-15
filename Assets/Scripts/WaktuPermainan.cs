using UnityEngine;
using UnityEngine.Events;

public class WaktuPermainan : MonoBehaviour
{
    [Header("Pengaturan")]
    [SerializeField] PanelStatus panel;          // Panel_Status
    [SerializeField] float durasiDetik = 120f;   // batas waktu awal
    [SerializeField] bool mulaiOtomatis = true;

    [Header("Dipanggil saat waktu habis")]
    public UnityEvent OnWaktuHabis;

    public float SisaWaktu { get; private set; }
    public bool Berjalan { get; private set; }

    void Start()
    {
        SisaWaktu = durasiDetik;
        Tampilkan();
        Berjalan = mulaiOtomatis;
    }

    void Update()
    {
        if (!Berjalan) return;

        SisaWaktu -= Time.deltaTime;
        if (SisaWaktu <= 0f)
        {
            SisaWaktu = 0f;
            Berjalan = false;
            Tampilkan();
            OnWaktuHabis?.Invoke();   // dipanggil satu kali saja
            return;
        }
        Tampilkan();
    }

    // Bisa dipanggil script lain
    public void Mulai()  => Berjalan = true;
    public void Jeda()   => Berjalan = false;

    public void Ulang()
    {
        SisaWaktu = durasiDetik;
        Tampilkan();
        Berjalan = true;
    }

    void Tampilkan()
    {
        if (panel != null) panel.SetWaktu(SisaWaktu);
    }
}