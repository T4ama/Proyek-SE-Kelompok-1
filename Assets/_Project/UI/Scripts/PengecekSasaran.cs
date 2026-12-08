using UnityEngine;

// =====================================================================
// PengecekSasaran
// Tujuan : membuktikan setiap tombol terlihat >= 2 derajat dari mata
//          pemain (pedoman 4.4: "sasaran >= 2°").
// Cara   : ukur sisi terkecil tombol (meter) dan jaraknya ke kepala,
//          lalu hitung sudut pandangnya (visual angle).
// Rumus  : sudut = 2 * atan( ukuran / (2 * jarak) )
// Hasil  : ditulis di Console sebagai LOLOS / GAGAL.
// =====================================================================
public class PengecekSasaran : MonoBehaviour
{
    // Mata pemain (objek Kepala, tinggi 1.6 m)
    [SerializeField] Transform kepala;

    // Daftar tombol yang dicek (Tombol_Mulai, Tombol_Evakuasi, ...)
    [SerializeField] RectTransform[] sasaran;

    // Batas minimal menurut pedoman
    [SerializeField] float batasDerajat = 2f;

    // Jarak-jarak uji (meter): ruangan sempit 1.2 m sampai jangkauan 3 m
    [SerializeField] float[] jarakUji = { 1.2f, 1.5f, 2f, 3f };

    // Dicek otomatis sekali saat Play dimulai
    void Start() => Cek();

    // Tekan F2 kapan saja untuk cek ulang (misalnya setelah berjalan)
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F2)) Cek();
    }

    // Mengecek semua tombol di daftar sasaran
    void Cek()
    {
        foreach (var t in sasaran)
        {
            if (t == null) continue;   // lewati kolom yang kosong

            // Ambil 4 sudut tombol dalam koordinat dunia (meter).
            // Urutan: [0] kiri-bawah, [1] kiri-atas, [2] kanan-atas, [3] kanan-bawah
            Vector3[] s = new Vector3[4];
            t.GetWorldCorners(s);

            float lebar  = Vector3.Distance(s[0], s[3]);   // kiri-bawah ke kanan-bawah
            float tinggi = Vector3.Distance(s[0], s[1]);   // kiri-bawah ke kiri-atas

            // Pakai sisi terkecil, karena sisi itu yang paling sulit dibidik
            float sisiKecil = Mathf.Min(lebar, tinggi);

            // 1) Jarak sebenarnya saat ini dari kepala ke tombol
            float jarakSekarang = Vector3.Distance(kepala.position, t.position);
            Lapor(t.name, sisiKecil, jarakSekarang, "sekarang");

            // 2) Jarak-jarak uji, untuk bukti di laporan
            foreach (float d in jarakUji) Lapor(t.name, sisiKecil, d, "uji");
        }
    }

    // Menghitung sudut lalu menulis hasilnya ke Console
    void Lapor(string nama, float ukuran, float jarak, string jenis)
    {
        // Rumus visual angle, hasil diubah dari radian ke derajat
        float derajat = 2f * Mathf.Atan(ukuran / (2f * jarak)) * Mathf.Rad2Deg;

        string hasil = derajat >= batasDerajat ? "LOLOS" : "GAGAL";

        // Contoh output:
        // [2°] Tombol_Mulai | 12.0 cm | 3.00 m (uji) | 2.29° | LOLOS
        Debug.Log($"[2°] {nama} | {ukuran * 100f:F1} cm | {jarak:F2} m ({jenis}) | {derajat:F2}° | {hasil}");
    }
}