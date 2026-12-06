using UnityEngine;

// Gerak pemain mode desktop (HANYA untuk uji UI).
// Kecepatan dipengaruhi kondisi: Panik lebih cepat, Ragu-ragu melambat.
[RequireComponent(typeof(CharacterController))]
public class PemainDesktop : MonoBehaviour
{
    [SerializeField] Transform kepala;          // tinggi 1.6 m
    [SerializeField] float kecepatan = 1.4f;    // m/detik, jalan kaki
    [SerializeField] float pengaliLari = 2f;    // tahan Shift = 2x lebih cepat
    [SerializeField] float kepekaanMouse = 2f;

    [Header("Pengaruh kondisi")]
    [SerializeField] KondisiPemain kondisi;     // seret objek Pemain
    [SerializeField] float pengaliPanik = 1.3f; // panik: terburu-buru
    [SerializeField] float pengaliRagu = 0.6f;  // ragu-ragu: melambat

    CharacterController pengendali;
    float sudutAtasBawah;

    void Start()
    {
        pengendali = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
    }

    // Mengembalikan pengali kecepatan sesuai kondisi sekarang
    float PengaliKondisi()
    {
        if (kondisi == null) return 1f;   // kalau slot kosong, jalan normal
        switch (kondisi.Sekarang)
        {
            case KondisiPemain.Kondisi.Panik:    return pengaliPanik;
            case KondisiPemain.Kondisi.RaguRagu: return pengaliRagu;
            default:                             return 1f;
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0)) Cursor.lockState = CursorLockMode.Locked;
        if (Cursor.lockState != CursorLockMode.Locked) return;

        // Menoleh kiri-kanan (badan) dan atas-bawah (kepala)
        transform.Rotate(0f, Input.GetAxis("Mouse X") * kepekaanMouse, 0f);
        sudutAtasBawah = Mathf.Clamp(sudutAtasBawah - Input.GetAxis("Mouse Y") * kepekaanMouse, -80f, 80f);
        kepala.localEulerAngles = new Vector3(sudutAtasBawah, 0f, 0f);

        // Arah jalan dari WASD
        Vector3 arah = transform.right * Input.GetAxis("Horizontal")
                     + transform.forward * Input.GetAxis("Vertical");

        // Kecepatan akhir = dasar x lari (Shift) x kondisi
        float laju = kecepatan * PengaliKondisi();
        if (Input.GetKey(KeyCode.LeftShift)) laju *= pengaliLari;

        pengendali.SimpleMove(arah * laju);
    }
}