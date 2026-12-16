
using UnityEngine;

public class PlafonRuntuh : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private Animator animatorPlafon;

    [Header("Peluang Runtuh")]
    [SerializeField, Range(0f, 1f)]
    private float peluangRuntuh = 0.5f;

    private bool sudahDipicu = false;

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Plafon] Trigger tersentuh oleh: " + other.name);

        if (sudahDipicu) return;
        if (other.GetComponentInParent<CharacterController>() == null) return;

        sudahDipicu = true;

        if (Random.value <= peluangRuntuh)
        {
            Debug.Log("[Plafon] Plafon runtuh!");
            animatorPlafon.SetTrigger("Runtuh");
        }
        else
        {
            Debug.Log("[Plafon] Plafon tidak runtuh.");
        }
    }
}
