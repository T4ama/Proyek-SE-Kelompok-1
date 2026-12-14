using UnityEngine;

// Mengayunkan kaki & lengan Tubuh_Pemain sesuai kecepatan pemain (diam/jalan/lari).
public class GerakTubuh : MonoBehaviour
{
    [SerializeField] CharacterController pengendali;   // seret objek Pemain
    [SerializeField] Transform kakiKiri, kakiKanan, lenganKiri, lenganKanan;
    [SerializeField] float sudutKaki = 30f;       // ayunan kaki maks (derajat)
    [SerializeField] float sudutLengan = 25f;     // ayunan lengan maks (derajat)
    [SerializeField] float panjangLangkah = 1.4f; // meter per satu siklus kiri-kanan
    [SerializeField] float lajuJalan = 1.4f;      // samakan dengan Kecepatan di PemainDesktop

    Quaternion awKakiKi, awKakiKa, awLenganKi, awLenganKa;  // pose berdiri
    float fase;   // posisi dalam siklus ayunan
    float besar;  // 0 = diam, 1 = jalan, >1 = lari

    void Start()
    {
        // Simpan pose awal supaya ayunan ditambahkan di atas pose berdiri
        awKakiKi = kakiKiri.localRotation;   awKakiKa = kakiKanan.localRotation;
        awLenganKi = lenganKiri.localRotation; awLenganKa = lenganKanan.localRotation;
    }

    void Update()
    {
        // 1. Kecepatan mendatar (jatuh/lompat tidak dihitung)
        Vector3 v = pengendali.velocity; v.y = 0f;
        float laju = v.magnitude;

        // 2. Besar ayunan berubah halus, tidak langsung kaku saat berhenti
        besar = Mathf.MoveTowards(besar, Mathf.Clamp(laju / lajuJalan, 0f, 1.5f), 4f * Time.deltaTime);

        // 3. Satu siklus sinus tiap maju sepanjang panjangLangkah, jadi kaki tidak "meluncur"
        fase += laju / panjangLangkah * 2f * Mathf.PI * Time.deltaTime;
        float ayun = Mathf.Sin(fase) * besar;

        // 4. Kaki kiri maju saat kaki kanan mundur; lengan berlawanan dengan kaki di sisinya
        kakiKiri.localRotation    = awKakiKi   * Quaternion.Euler( ayun * sudutKaki, 0f, 0f);
        kakiKanan.localRotation   = awKakiKa   * Quaternion.Euler(-ayun * sudutKaki, 0f, 0f);
        lenganKiri.localRotation  = awLenganKi * Quaternion.Euler(-ayun * sudutLengan, 0f, 0f);
        lenganKanan.localRotation = awLenganKa * Quaternion.Euler( ayun * sudutLengan, 0f, 0f);
    }
}