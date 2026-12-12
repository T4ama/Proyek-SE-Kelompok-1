using UnityEngine;

// =====================================================================
// PanelIkutPemain  (lazy follow / body-locked UI)
// Pedoman 4.4: panel TIDAK boleh menempel di kepala (head-locked).
//
// Cara kerja:
// - Posisi ideal panel: 1.5 m di depan pemain, 15° di bawah garis mata.
// - Selama pemain menoleh kurang dari 35° (zona diam), panel DIAM.
// - Kalau menoleh lebih dari 35°, atau pemain berjalan menjauh,
//   panel MENYUSUL pelan sampai kembali tepat di depan (< 5°).
// - Dua batas berbeda (35° untuk mulai, 5° untuk berhenti) disebut
//   HISTERESIS: mencegah panel bergetar bolak-balik di sekitar batas.
// =====================================================================
public class PanelIkutPemain : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] Transform kepala;          // objek Kepala = mata pemain (tinggi 1.6 m)

    [Header("Posisi ideal panel")]
    [SerializeField] float jarak = 1.5f;        // jarak dari mata (meter)
    [SerializeField] float turunDerajat = 15f;  // turun di bawah garis mata, nyaman untuk leher

    [Header("Kapan panel menyusul")]
    [SerializeField] float zonaDiam = 35f;      // menoleh > 35° -> mulai menyusul
    [SerializeField] float zonaBerhenti = 5f;   // selisih < 5° -> berhenti menyusul
    [SerializeField] float batasJauh = 0.5f;    // tertinggal > 0.5 m (karena berjalan) -> menyusul

    [Header("Gerak")]
    [SerializeField] float kecepatan = 2.5f;    // makin besar makin cepat menyusul

    bool sedangMenyusul;   // true = panel sedang bergerak menuju posisi ideal

    // Dipanggil sekali saat Play dimulai
    void Start()
    {
        // Langsung taruh panel di posisi ideal supaya tidak "terbang" dari jauh
        transform.position = HitungTujuan();
        HadapKeKepala();
    }

    // LateUpdate dipanggil SETELAH semua Update (setelah pemain bergerak),
    // sehingga posisi panel dihitung dari posisi pemain yang terbaru
    void LateUpdate()
    {
        Vector3 tujuan = HitungTujuan();

        // Seberapa jauh pemain menoleh dari arah panel (kiri-kanan saja)
        float selisih = Vector3.Angle(
            Datar(kepala.forward),                          // arah pandang
            Datar(transform.position - kepala.position));   // arah ke panel

        // Seberapa jauh panel dari posisi idealnya (meter)
        float tertinggal = Vector3.Distance(transform.position, tujuan);

        // 1) Cek apakah perlu MULAI menyusul
        if (!sedangMenyusul && (selisih > zonaDiam || tertinggal > batasJauh))
            sedangMenyusul = true;

        // 2) Kalau sedang menyusul, gerakkan panel sedikit demi sedikit
        if (sedangMenyusul)
        {
            // Lerp = bergerak sebagian jarak tiap frame -> gerak halus, melambat di akhir
            transform.position = Vector3.Lerp(transform.position, tujuan, kecepatan * Time.deltaTime);

            // 3) Cek apakah sudah sampai -> BERHENTI menyusul
            if (selisih < zonaBerhenti && tertinggal < 0.05f)
                sedangMenyusul = false;
        }

        // Panel selalu menghadap mata supaya teks tidak terlihat miring
        HadapKeKepala();
    }

    // Menghitung posisi ideal: 1.5 m di depan, turun 15°
    Vector3 HitungTujuan()
    {
        Vector3 depan = Datar(kepala.forward);              // arah depan tanpa naik-turun
        Vector3 kanan = Vector3.Cross(Vector3.up, depan);   // sumbu putar untuk "menunduk"
        Vector3 arah  = Quaternion.AngleAxis(turunDerajat, kanan) * depan;  // depan, turun 15°
        return kepala.position + arah * jarak;
    }

    // Memutar panel agar menghadap ke mata pemain
    void HadapKeKepala()
    {
        transform.rotation = Quaternion.LookRotation(transform.position - kepala.position);
    }

    // Membuang komponen naik-turun (y) dari sebuah arah,
    // supaya panel hanya bereaksi saat pemain menoleh kiri-kanan
    Vector3 Datar(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
    }
}