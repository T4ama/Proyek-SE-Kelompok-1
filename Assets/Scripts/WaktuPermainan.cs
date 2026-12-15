
using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class WaktuPermainan : MonoBehaviour
{
    [Header("Pengaturan Timer")]
    [SerializeField] float durasiDetik = 180f;
    [SerializeField] bool mulaiOtomatis = true;

    [Header("Tampilan Timer")]
    [SerializeField] TMP_Text teksWaktu;

    [Header("Dipanggil Saat Waktu Habis")]
    public UnityEvent OnWaktuHabis;

    public float SisaWaktu { get; private set; }
    public bool Berjalan { get; private set; }

    void Start()
    {
        SisaWaktu = durasiDetik;
        Berjalan = mulaiOtomatis;
        Tampilkan();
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
            OnWaktuHabis?.Invoke();
            return;
        }

        Tampilkan();
    }

    public void Mulai()
    {
        Berjalan = true;
    }

    public void Jeda()
    {
        Berjalan = false;
    }

    public void Ulang()
    {
        SisaWaktu = durasiDetik;
        Berjalan = true;
        Tampilkan();
    }

    void Tampilkan()
    {
        if (teksWaktu == null) return;

        int menit = Mathf.FloorToInt(SisaWaktu / 60);
        int detik = Mathf.FloorToInt(SisaWaktu % 60);

        teksWaktu.text = menit.ToString("00") + ":" + detik.ToString("00");
    }
}
