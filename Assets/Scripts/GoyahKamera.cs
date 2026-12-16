using UnityEngine;

// Pandangan bergoyang sesuai kondisi:
// Panik = goyah kuat & cepat, Ragu-ragu = sedikit, Tenang = diam.
public class GoyahKamera : MonoBehaviour
{
    [SerializeField] KondisiPemain kondisi;   // seret objek Pemain
    [SerializeField] float sudutPanik = 3f;   // miring maks saat panik (derajat)
    [SerializeField] float sudutRagu = 1f;    // miring maks saat ragu-ragu

    Vector3 posAwal;   // posisi kepala normal (tinggi 1.6 m)
    float kuat;        // kekuatan goyang sekarang (berubah halus)

    void Start() { posAwal = transform.localPosition; }

    // LateUpdate berjalan SETELAH PemainDesktop mengatur arah kepala,
    // jadi goyangan ditambahkan di atasnya tanpa mengganggu gerak mouse.
    void LateUpdate()
    {
        float target = 0f, laju = 1f;
        if (kondisi.Sekarang == KondisiPemain.Kondisi.Panik)         { target = sudutPanik; laju = 3f; }
        else if (kondisi.Sekarang == KondisiPemain.Kondisi.RaguRagu) { target = sudutRagu; }

        kuat = Mathf.Lerp(kuat, target, 2f * Time.deltaTime);  // transisi halus

        // Perlin noise = goyang acak tapi mulus (tidak patah-patah)
        float t = Time.time * laju;
        float miring = (Mathf.PerlinNoise(t, 0f) - 0.5f) * 2f * kuat;
        float geser  = (Mathf.PerlinNoise(0f, t) - 0.5f) * 0.02f * kuat;

        transform.localRotation *= Quaternion.Euler(0f, 0f, miring);  // miring kiri-kanan
        transform.localPosition = posAwal + new Vector3(geser, 0f, 0f);
    }
}