
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class FirePropagation : MonoBehaviour
{
    [Header("Pengaturan Penyebaran")]
    [SerializeField] private float spreadDelay = 10f;
    [SerializeField] private float spreadDistance = 2f;
    [SerializeField] private int maxSpreadGenerations = 2;

    [Header("Pengecekan Tembok")]
    [SerializeField] private LayerMask wallLayers = ~0;
    [SerializeField] private float detectionRadius = 0.25f;

    [Header("Generasi")]
    [SerializeField] private int generation = 0;

    private FireSource fireSource;
    private bool hasSpread = false;

    private void Awake()
    {
        fireSource = GetComponent<FireSource>();
    }

    private void OnEnable()
    {
        FireSource.OnAnyIgnited += HandleAnyIgnited;
    }

    private void OnDisable()
    {
        FireSource.OnAnyIgnited -= HandleAnyIgnited;
    }

    private void HandleAnyIgnited(FireSource ignitedSource)
    {
        if (ignitedSource != fireSource) return;
        if (hasSpread) return;
        if (generation >= maxSpreadGenerations) return;
        if (fireSource == null || !fireSource.IsBurning) return;

        hasSpread = true;
        StartCoroutine(SpreadAfterDelay());
    }

    private IEnumerator SpreadAfterDelay()
    {
        yield return new WaitForSeconds(spreadDelay);

        if (fireSource == null || !fireSource.IsBurning)
            yield break;

        Vector3[] directions =
        {
            Vector3.forward,
            Vector3.back,
            Vector3.right,
            Vector3.left
        };

        foreach (Vector3 direction in directions)
        {
            Vector3 start = transform.position;
            Vector3 target = start + direction * spreadDistance;

            if (IsBlocked(start, direction))
                continue;

            GameObject newFire = Instantiate(
                gameObject,
                target,
                transform.rotation
            );

            FirePropagation newPropagation =
                newFire.GetComponent<FirePropagation>();

            if (newPropagation != null)
            {
                newPropagation.generation = generation + 1;
                newPropagation.hasSpread = false;
            }
        }
    }

    private bool IsBlocked(Vector3 start, Vector3 direction)
    {
        RaycastHit[] hits = Physics.SphereCastAll(
            start,
            detectionRadius,
            direction,
            spreadDistance,
            wallLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform))
                continue;

            return true;
        }

        return false;
    }
}
