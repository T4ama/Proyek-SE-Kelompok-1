using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class FirePropagation : MonoBehaviour
{
    [Header("Pengaturan Penyebaran")]
    [SerializeField] private float spreadDelay = 2f;
    [SerializeField] private float spreadDistance = 1f;
    [SerializeField] private int maxSpreadGenerations = 3;

    [Header("Pengecekan Tembok")]
    [SerializeField] private LayerMask wallLayers = ~0;
    [SerializeField] private float detectionRadius = 0.2f;
    [SerializeField] private float castHeight = 0.5f;

    [Header("Pencegah Duplikasi")]
    [SerializeField] private float duplicateRadius = 0.5f;

    [Header("Generasi")]
    [SerializeField] private int generation = 0;

    private static readonly List<FirePropagation> activeFires =
        new List<FirePropagation>();

    private FireSource fireSource;
    private bool hasSpread;

    private void Awake()
    {
        fireSource = GetComponent<FireSource>();
    }

    private void OnEnable()
    {
        if (!activeFires.Contains(this))
            activeFires.Add(this);

        FireSource.OnAnyIgnited += HandleAnyIgnited;
    }

    private void OnDisable()
    {
        activeFires.Remove(this);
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
            Vector3 target =
                transform.position + direction * spreadDistance;

            if (IsBlocked(direction))
                continue;

            if (IsFireNearby(target))
                continue;

            GameObject clone = Instantiate(
                gameObject,
                target,
                transform.rotation
            );

            FireSource cloneSource =
                clone.GetComponent<FireSource>();

            FirePropagation clonePropagation =
                clone.GetComponent<FirePropagation>();

            if (clonePropagation != null)
            {
                clonePropagation.generation = generation + 1;
                clonePropagation.hasSpread = false;
            }

            if (cloneSource != null)
            {
                cloneSource.Ignite();
            }
            else
            {
                Debug.LogError(
                    "[FirePropagation] Clone tidak memiliki FireSource!"
                );
            }

            Debug.Log("[FirePropagation] Api baru dibuat: " + clone.name);
        }
    }

    private bool IsBlocked(Vector3 direction)
    {
        Vector3 origin =
            transform.position + Vector3.up * castHeight;

        RaycastHit[] hits = Physics.SphereCastAll(
            origin,
            detectionRadius,
            direction,
            spreadDistance,
            wallLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.collider.GetComponentInParent<FireSource>() != null)
                continue;

            return true;
        }

        return false;
    }

    private bool IsFireNearby(Vector3 target)
    {
        for (int i = activeFires.Count - 1; i >= 0; i--)
        {
            FirePropagation other = activeFires[i];

            if (other == null)
            {
                activeFires.RemoveAt(i);
                continue;
            }

            if (other == this)
                continue;

            Vector3 a = other.transform.position;
            Vector3 b = target;

            a.y = 0f;
            b.y = 0f;

            if (Vector3.Distance(a, b) < duplicateRadius)
                return true;
        }

        return false;
    }
}