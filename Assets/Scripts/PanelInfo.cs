using UnityEngine;
using TMPro;

// Canvas dunia mengikuti badan pemain, terpisah dari rotasi kepala dan HUD.
public class PanelInfo : MonoBehaviour
{
    [SerializeField] KondisiPemain kondisi;
    [SerializeField] TMP_Text teks;

    PemainDesktop pemain;
    Canvas panel;
    KondisiPemain.Kondisi terakhir;

    void Start()
    {
        pemain = GetComponentInParent<PemainDesktop>();
        var wadah = new GameObject("Solusi_BodyLocked", typeof(RectTransform), typeof(Canvas));
        panel = wadah.GetComponent<Canvas>();
        panel.renderMode = RenderMode.WorldSpace;
        panel.enabled = false;
        var bidang = (RectTransform)wadah.transform;
        bidang.SetParent(pemain.transform, false);
        bidang.sizeDelta = new Vector2(900f, 180f);
        transform.SetParent(bidang, false);
        var kotak = (RectTransform)transform;
        kotak.anchorMin = Vector2.zero;
        kotak.anchorMax = Vector2.one;
        kotak.offsetMin = kotak.offsetMax = Vector2.zero;
    }

    void LateUpdate()
    {
        var sekarang = kondisi.Sekarang;
        panel.enabled = !pemain.Mati && !pemain.Selesai && sekarang != KondisiPemain.Kondisi.Tenang;
        if (!panel.enabled) return;

        if (terakhir != sekarang)
        {
            terakhir = sekarang;
            teks.text = sekarang == KondisiPemain.Kondisi.Panik
                ? "Berhenti sejenak! Tutup hidung, merunduk di bawah asap, jangan pakai lift."
                : "Tarik napas. Cari tanda EXIT terdekat dan ikuti jalurnya.";
        }

        // Dekat dinding, geser panel mendekat sambil menjaga ukuran sudutnya.
        Transform badan = pemain.transform;
        float jarak = 1.45f;
        if (Physics.Raycast(badan.position + Vector3.up * 1.6f, badan.forward - badan.up * 0.25f,
            out var hit, 1.55f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            jarak = Mathf.Clamp(hit.distance * 0.9f, 0.34f, jarak);

        panel.transform.localPosition = new Vector3(0f, 1.6f - jarak * 0.25f, jarak);
        panel.transform.localScale = Vector3.one * (jarak * 0.0008f);
    }
}
