using UnityEngine;
using UnityEngine.UI;

// Dipasang di objek Pemain. Kalau menyentuh objek ber-tag "Api":
// stres naik + layar berkedip merah. Ada jeda supaya tidak berulang tiap frame.
public class PemicuApi : MonoBehaviour
{
    [SerializeField] KondisiPemain kondisi;
    [SerializeField] Image flashApi;     // Flash_API
    [SerializeField] float stresApi = 20f;
    [SerializeField] float jeda = 1.5f;
    [SerializeField] float kekuatanFlash = 0.5f;

    float sisaJeda;

    void Update()
    {
        if (flashApi != null && flashApi.color.a > 0f)
        {
            Color c = flashApi.color;
            c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime * 2f);
            flashApi.color = c;
        }
        if (sisaJeda > 0f) sisaJeda -= Time.deltaTime;
    }

    void OnTriggerEnter(Collider other)
    {
        if (flashApi == null || !other.CompareTag("Api")) return;
        if (sisaJeda > 0f) return;

        sisaJeda = jeda;
        kondisi.TambahStres(stresApi);

        Color c = flashApi.color;
        c.a = kekuatanFlash;
        flashApi.color = c;
    }
}