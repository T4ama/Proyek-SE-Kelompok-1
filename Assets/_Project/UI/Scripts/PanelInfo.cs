using UnityEngine;
using TMPro;

// Mengganti petunjuk di panel sesuai kondisi pemain.
public class PanelInfo : MonoBehaviour
{
    [SerializeField] KondisiPemain kondisi;   // seret objek Pemain
    [SerializeField] TMP_Text teks;           // seret Teks_Info

    KondisiPemain.Kondisi terakhir;
    bool sudahDiisi;

    void Update()
    {
        if (sudahDiisi && kondisi.Sekarang == terakhir) return;  // tidak berubah, lewati
        terakhir = kondisi.Sekarang;
        sudahDiisi = true;

        switch (terakhir)
        {
            case KondisiPemain.Kondisi.Panik:
                teks.text = "Berhenti sejenak! Tutup hidung, merunduk di bawah asap, jangan pakai lift.";
                break;
            case KondisiPemain.Kondisi.RaguRagu:
                teks.text = "Tarik napas. Cari tanda EXIT terdekat dan ikuti jalurnya.";
                break;
            default:  // Tenang
                teks.text = "Ikuti tanda EXIT. Berjalan cepat, jangan berlari.";
                break;
        }
    }
}