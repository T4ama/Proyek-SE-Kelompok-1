using UnityEngine;
using TMPro;

// Mengganti petunjuk di panel sesuai kondisi pemain (berisi solusi tindakan).
// Posisi dan ukuran panel diatur manual di Inspector, bukan dari script ini.
public class PanelInfo : MonoBehaviour
{
    [SerializeField] KondisiPemain kondisi;   // seret objek Pemain
    [SerializeField] TMP_Text teks;           // seret Text_Info

    KondisiPemain.Kondisi terakhir;
    bool sudahDiisi;

    void Update()
    {
        if (kondisi == null || teks == null) return;

        if (sudahDiisi && kondisi.Sekarang == terakhir) return;  // tidak berubah, lewati
        terakhir = kondisi.Sekarang;
        sudahDiisi = true;

        switch (terakhir)
        {
            case KondisiPemain.Kondisi.Panik:
                teks.text = "Tenangkan diri: tarik napas, tutup hidung dengan kain, dan merunduk di bawah asap.";
                break;
            case KondisiPemain.Kondisi.RaguRagu:
                teks.text = "Segera putuskan: pilih jalur terdekat yang bebas api dan mulai bergerak.";
                break;
            default:  // Tenang
                teks.text = "Pertahankan ketenangan: merunduk di bawah asap, gunakan tangga darurat, jangan pakai lift.";
                break;
        }
    }
}