using UnityEngine;

[DisallowMultipleComponent]
public class FireDoor : MonoBehaviour
{
    [Header("Engsel")]
    public Transform[] hinges;

    [Tooltip("+1 = daun mengayun ke sisi +Z lokal pintu, -1 = ke sisi -Z lokal.")]
    public float swing = 1f;

    [Header("Gerak")]
    public float openAngle = 95f;
    public float openDuration = 0.8f;
    [Range(0f, 1f)] public float startOpen = 0f;

    [Header("Interaksi")]
    public bool locked = false;
    public bool openOnApproach = true;
    public bool autoClose = false;
    public float closeDelay = 4f;
    public string openerTag = "Player";
    [Tooltip("Objek dengan CharacterController juga membuka pintu, walau tagnya bukan openerTag.")]
    public bool openForCharacters = true;

    private float[] leafSide;       // +1 = daun memanjang ke +X dari engselnya, -1 = ke -X
    private float t;                // 0 = tertutup, 1 = terbuka penuh
    private float target;
    private int occupants;
    private float leaveTime;

    public bool IsOpen { get { return target > 0.5f; } }

    private void Awake()
    {
        SetPose(startOpen);
    }

    private void Update()
    {
        if (autoClose && occupants <= 0 && target > 0f && Time.time - leaveTime > closeDelay)
            target = 0f;

        if (!Mathf.Approximately(t, target))
        {
            t = Mathf.MoveTowards(t, target, Time.deltaTime / Mathf.Max(0.05f, openDuration));
            Apply();
        }
    }

    // Langsung menaruh pintu pada posisi tertentu (0..1) tanpa animasi.
    public void SetPose(float value)
    {
        t = target = Mathf.Clamp01(value);
        CacheSides();
        Apply();
    }

    public bool Open()
    {
        if (locked) return false;
        target = 1f;
        return true;
    }

    public void Close()
    {
        target = 0f;
    }

    public void Toggle()
    {
        if (IsOpen) Close(); else Open();
    }

    [ContextMenu("Buka")]
    private void MenuOpen() { Open(); }

    [ContextMenu("Tutup")]
    private void MenuClose() { Close(); }

    private void CacheSides()
    {
        if (hinges == null) hinges = new Transform[0];
        if (leafSide != null && leafSide.Length == hinges.Length) return;

        leafSide = new float[hinges.Length];
        for (int i = 0; i < hinges.Length; i++)
        {
            float side = 1f;
            if (hinges[i] != null && hinges[i].childCount > 0)
                side = hinges[i].GetChild(0).localPosition.x >= 0f ? 1f : -1f;
            leafSide[i] = side;
        }
    }

    private void Apply()
    {
        CacheSides();
        float e = Mathf.SmoothStep(0f, 1f, t);
        for (int i = 0; i < hinges.Length; i++)
        {
            if (hinges[i] == null) continue;
            // Daun di sisi +X engsel berputar negatif agar ujungnya bergerak ke arah swing, dan sebaliknya.
            float angle = openAngle * e * (leafSide[i] > 0f ? -swing : swing);
            hinges[i].localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsOpener(other)) return;
        occupants++;
        if (openOnApproach && !locked) target = 1f;
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsOpener(other)) return;
        occupants = Mathf.Max(0, occupants - 1);
        leaveTime = Time.time;
    }

    private bool IsOpener(Collider c)
    {
        if (c == null || c.isTrigger) return false;

        if (!string.IsNullOrEmpty(openerTag) && (c.tag == openerTag || c.transform.root.tag == openerTag))
            return true;

        if (!openForCharacters) return false;
        return c.GetComponentInParent<CharacterController>() != null;
    }
}
