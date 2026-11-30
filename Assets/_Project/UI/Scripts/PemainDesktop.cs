using UnityEngine;

// Gerak pemain mode desktop (HANYA untuk uji UI).
[RequireComponent(typeof(CharacterController))]
public class PemainDesktop : MonoBehaviour
{
    [SerializeField] Transform kepala;          // tinggi 1.6 m
    [SerializeField] float kecepatan = 1.4f;    // m/detik, jalan kaki
    [SerializeField] float kepekaanMouse = 2f;

    CharacterController pengendali;
    float sudutAtasBawah;

    void Start()
    {
        pengendali = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0)) Cursor.lockState = CursorLockMode.Locked;
        if (Cursor.lockState != CursorLockMode.Locked) return;

        transform.Rotate(0f, Input.GetAxis("Mouse X") * kepekaanMouse, 0f);
        sudutAtasBawah = Mathf.Clamp(sudutAtasBawah - Input.GetAxis("Mouse Y") * kepekaanMouse, -80f, 80f);
        kepala.localEulerAngles = new Vector3(sudutAtasBawah, 0f, 0f);

        Vector3 arah = transform.right * Input.GetAxis("Horizontal")
                     + transform.forward * Input.GetAxis("Vertical");
        pengendali.SimpleMove(arah * kecepatan);
    }
}