using UnityEngine;

// Pandangan bergoyang sesuai kondisi:
// Panik = goyah kuat & cepat, Ragu-ragu = sedikit, Tenang = diam.
public class UmpanBalikGerak : MonoBehaviour
{
    [SerializeField] KondisiPemain kondisi;   // seret objek Pemain
    [SerializeField] float sudutPanik = 3f;   // miring maks saat panik (derajat)
    [SerializeField] float sudutRagu = 1f;    // miring maks saat ragu-ragu

    Vector3 posAwal;   // posisi kepala normal (tinggi 1.6 m)
    float kuat;        // kekuatan goyang sekarang (berubah halus)

    IRunReadings pemain;
    float getaran;
    AudioSource denyut;
    AudioClip bunyi;

    void Start()
    {
        posAwal = transform.localPosition;
        pemain = GetComponentInParent<IRunProvider>()?.Readings;
    }

    // Dua ketukan rendah per siklus, tanpa berkas audio eksternal.
    void SiapkanDenyut()
    {
        const int frekuensi = 22050;
        var sampel = new float[frekuensi * 3 / 4];
        for (int i = 0; i < sampel.Length; i++)
        {
            float t = i / (float)frekuensi;
            bool kedua = t >= 0.18f;
            if (kedua) t -= 0.18f;
            float fase = Mathf.PI * 2f * (kedua ? 90f : 115f) * t;
            float amplitudo = Mathf.Min(t * 100f, 1f) * Mathf.Exp(-32f * t);
            sampel[i] = Mathf.Sin(fase) * amplitudo * (kedua ? 0.65f : 1f);
        }
        bunyi = AudioClip.Create("Denyut panas", sampel.Length, 1, frekuensi, false);
        bunyi.SetData(sampel, 0);
        denyut = gameObject.AddComponent<AudioSource>();
        denyut.playOnAwake = false;
        denyut.loop = true;
        denyut.clip = bunyi;
        denyut.volume = 0.35f;
    }

    void OnDisable()
    {
        if (denyut != null) denyut.Stop();
    }

    void OnDestroy()
    {
        if (bunyi != null) Destroy(bunyi);
    }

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

        // Getaran singkat berulang hanya ketika menerima panas langsung.
        bool panas = pemain != null && pemain.TerkenaPanas && !SceneTransition.IsBusy;
        if (panas && denyut == null) SiapkanDenyut();
        if (panas && !denyut.isPlaying) denyut.Play();
        if (!panas && denyut != null && denyut.isPlaying) denyut.Stop();

        if (panas || getaran > 0f)
        {
            getaran = Mathf.MoveTowards(getaran, panas ? 1f : 0f, Time.deltaTime * 8f);
            float fase = Time.time * Mathf.PI * 2f;
            miring += getaran * 0.55f * Mathf.Sin(fase * 11f);
            geser += getaran * 0.008f * Mathf.Sin(fase * 8f);
        }

        if (SceneTransition.IsBusy) return;
        transform.localRotation *= Quaternion.Euler(0f, 0f, miring);  // miring kiri-kanan
        transform.localPosition = posAwal + new Vector3(geser, 0f, 0f);
    }
}