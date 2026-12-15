using UnityEngine;

// Kecepatan gerak independen dari kondisi AI karena diukur sebagai fitur telemetri.
[RequireComponent(typeof(CharacterController))]
public class PemainDesktop : MonoBehaviour
{
    [SerializeField] Transform kepala;          // tinggi 1.6 m
    [SerializeField] float kecepatan = 1.7f;           // m/detik, jalan kaki
    [SerializeField] float pengaliLari = 2.6f / 1.7f; // lari 2,6 m/s
    [SerializeField] float kepekaanMouse = 2f;

    CharacterController pengendali;
    TelemetryExtractor telemetri;
    float sudutAtasBawah;

    void Start()
    {
        pengendali = GetComponent<CharacterController>();
        if (!TryGetComponent(out telemetri))
            telemetri = gameObject.AddComponent<TelemetryExtractor>();
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0)) Cursor.lockState = CursorLockMode.Locked;
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            telemetri.ResetWindow();
            return;
        }

        // Menoleh kiri-kanan (badan) dan atas-bawah (kepala)
        float putaran = Input.GetAxis("Mouse X") * kepekaanMouse;
        float sudutSebelum = sudutAtasBawah;
        transform.Rotate(0f, putaran, 0f);
        sudutAtasBawah = Mathf.Clamp(sudutAtasBawah - Input.GetAxis("Mouse Y") * kepekaanMouse, -80f, 80f);
        kepala.localEulerAngles = new Vector3(sudutAtasBawah, 0f, 0f);

        // Arah jalan dari WASD
        Vector3 arah = transform.right * Input.GetAxis("Horizontal")
                     + transform.forward * Input.GetAxis("Vertical");
        if (arah.sqrMagnitude > 1f) arah.Normalize();

        float laju = kecepatan;
        if (Input.GetKey(KeyCode.LeftShift)) laju *= pengaliLari;

        Vector3 posisiSebelum = transform.position;
        pengendali.SimpleMove(arah * laju);

        // Gunakan sudut kendali sebelum GoyahKamera menambahkan efek di LateUpdate.
        Vector2 perubahanPandang = new Vector2(putaran, sudutAtasBawah - sudutSebelum);
        telemetri.RecordFrame(transform.position - posisiSebelum, perubahanPandang);
    }
}
