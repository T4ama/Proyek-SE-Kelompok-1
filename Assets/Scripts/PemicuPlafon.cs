using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class PemicuPlafon : MonoBehaviour
{
    [SerializeField] Animator plafon;
    [SerializeField, Range(0, 100)] int peluangPersen = 50;

    void Reset()
    {
        plafon = GetComponentInParent<Animator>();
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider lain)
    {
        if (!isActiveAndEnabled || !lain.CompareTag("Player") || plafon == null) return;
        if (lain.TryGetComponent<PemainDesktop>(out var pemain) && (pemain.Mati || pemain.Selesai)) return;
        if (plafon.GetBool("Mulai")) return;

        // Undi hanya saat masuk. Jika gagal, pemain harus keluar lalu masuk lagi.
        if (DecisionRules.SamplePercent(peluangPersen))
            plafon.SetBool("Mulai", true);
    }
}
