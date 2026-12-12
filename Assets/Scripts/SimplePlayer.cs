// Pemain orang pertama untuk menguji simulasi: berjalan, melihat, membuka pintu, dan memicu semua event yang ada.
//
// Pasang: GameObject kosong "Player" > Add Component > SimplePlayer (CharacterController ditambahkan otomatis).
// Kamera: jadikan Main Camera anak dari Player, atau biarkan skrip membuat kamera sendiri
// (hapus Main Camera lama di scene agar tidak ada dua AudioListener).
//
// Kontrol: WASD/panah = jalan, Shift = lari, mouse = melihat, E = buka/tutup pintu, R = ulangi dari titik awal,
//          Esc = lepas kursor, klik kiri = kunci kursor lagi.
//
// Event yang dipicu:
//   - Pintu FireDoor membuka sendiri saat pemain mendekat (trigger di depan pintu).
//   - Pintu yang dianimasikan lewat Animator: dibuka/ditutup dengan menyetel parameter Bool "Open" pada Animator
//     di dalam objek pintu (nama animatorBoolName). Dipicu dengan tombol E atau otomatis saat mendekat.
//   - ExitZone (trigger bertag "Exit") -> pemain dianggap selamat, UnityEvent onReachedExit dipanggil.
//   - Trigger di dalam objek bernama "Event_..." (mis. Event_PlafonRuntuh/Pemicu) menyetel parameter Bool "Mulai"
//     pada Animator objek itu menjadi true, sehingga animasi event berjalan.
//   - Zona panas dan asap dari FireSource mengurangi nyawa; nyawa habis -> UnityEvent onDied dipanggil.
//     Asap juga menggelapkan layar sesuai kepekatannya.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class SimplePlayer : MonoBehaviour
{
    [Header("Gerak")]
    public float walkSpeed = 1.7f;
    public float sprintSpeed = 2.6f;
    public float gravity = -20f;
    public float lookSensitivity = 2f;
    public float eyeHeight = 1.6f;
    public bool spawnAtStartPoint = true;

    [Header("Pintu")]
    public float interactDistance = 2.2f;
    [Tooltip("Nama parameter Bool pada Animator pintu buatan sendiri.")]
    public string animatorBoolName = "Open";
    public bool autoOpenAnimatorDoors = true;
    public bool autoCloseAnimatorDoors = false;

    [Header("Event animasi")]
    [Tooltip("Parameter Bool pada Animator objek Event_... yang disetel true saat pemain masuk ke trigger di dalamnya.")]
    public string eventBoolName = "Mulai";

    [Header("Bahaya api")]
    public bool takeFireDamage = true;
    public float maxHealth = 100f;
    public float heatDamagePerSecond = 30f;
    public float smokeDamagePerSecond = 10f;
    [Range(0f, 1f)] public float smokeThreshold = 0.2f;

    [Header("Event")]
    public UnityEvent onReachedExit;
    public UnityEvent onDied;

    private CharacterController cc;
    private TelemetryExtractor telemetry;
    private Camera cam;
    private float pitch;
    private float verticalVelocity;
    private float health;
    private float smoke;
    private float startTime;
    private float finishTime;
    private bool finished;
    private bool dead;
    private bool cursorLocked;
    private string hint = "";
    private Vector3 spawnPos;
    private float spawnYaw;

    private readonly List<Animator> animBuffer = new List<Animator>();
    private readonly List<Animator> scratch = new List<Animator>();
    private readonly Dictionary<Animator, bool> hasBoolCache = new Dictionary<Animator, bool>();
    private GUIStyle style;

    private void Awake()
    {
        cc = GetComponent<CharacterController>();
        telemetry = GetComponent<TelemetryExtractor>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;

        if (gameObject.tag == "Untagged") gameObject.tag = "Player";

        cam = GetComponentInChildren<Camera>();
        if (cam == null)
        {
            var go = new GameObject("Kamera");
            go.transform.SetParent(transform, false);
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        cam.transform.localPosition = new Vector3(0f, eyeHeight, 0f);
        cam.transform.localRotation = Quaternion.identity;

        health = maxHealth;
    }

    private void Start()
    {
        spawnPos = transform.position;
        spawnYaw = transform.eulerAngles.y;

        if (spawnAtStartPoint)
        {
            GameObject sp = GameObject.Find("StartPoint");
            if (sp != null)
            {
                spawnPos = sp.transform.position + Vector3.up * 0.05f;
                spawnYaw = sp.transform.eulerAngles.y;
            }
        }

        ResetRun();
        LockCursor(true);
    }

    private void Update()
    {
        if (RestartPressed()) ResetRun();
        HandleCursor();

        if (dead || finished)
        {
            hint = "";
            return;
        }

        Vector2 lookDelta = cursorLocked ? Look() : Vector2.zero;
        Vector3 beforeMove = transform.position;
        Move();
        if (telemetry != null) telemetry.RecordFrame(transform.position - beforeMove, lookDelta);
        Interact();
        Hazard();
    }

    // ---------------------------------------------------------------
    //  Gerak
    // ---------------------------------------------------------------
    private Vector2 Look()
    {
        Vector2 d = ReadLook() * lookSensitivity;
        float previousPitch = pitch;
        transform.Rotate(0f, d.x, 0f);
        pitch = Mathf.Clamp(pitch - d.y, -85f, 85f);
        cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        // Ambil sudut kendali setelah pembatasan pitch, sebelum efek goyangan kamera.
        return new Vector2(d.x, pitch - previousPitch);
    }

    private void Move()
    {
        Vector2 m = ReadMove();
        Vector3 dir = transform.right * m.x + transform.forward * m.y;
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        float speed = SprintHeld() ? sprintSpeed : walkSpeed;
        cc.Move((dir * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
    }

    private void ResetRun()
    {
        if (telemetry != null) telemetry.ResetWindow();
        cc.enabled = false;
        transform.position = spawnPos;
        transform.rotation = Quaternion.Euler(0f, spawnYaw, 0f);
        cc.enabled = true;

        pitch = 0f;
        verticalVelocity = 0f;
        health = maxHealth;
        smoke = 0f;
        dead = false;
        finished = false;
        startTime = Time.time;
        cam.transform.localRotation = Quaternion.identity;
    }

    // ---------------------------------------------------------------
    //  Pintu
    // ---------------------------------------------------------------
    private void Interact()
    {
        hint = "";
        RaycastHit hit;
        if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, interactDistance, ~0, QueryTriggerInteraction.Ignore))
            return;

        FireDoor fd = hit.collider.GetComponentInParent<FireDoor>();
        if (fd != null)
        {
            hint = fd.locked ? "Pintu terkunci" : "[E] " + (fd.IsOpen ? "Tutup" : "Buka") + " pintu";
            if (!fd.locked && InteractPressed()) fd.Toggle();
            return;
        }

        Transform root = FindRoot(hit.collider.transform, "Pintu");
        if (root == null) return;

        CollectAnimators(root);
        if (animBuffer.Count == 0) return;

        bool open = animBuffer[0].GetBool(animatorBoolName);
        hint = "[E] " + (open ? "Tutup" : "Buka") + " pintu";
        if (InteractPressed()) SetDoorAnimators(!open);
    }

    // Leluhur terdekat (termasuk objek itu sendiri) yang namanya diawali prefix.
    // Pintu: "Pintu" (Pintu_, PintuLobi_, PintuDarurat_). Event animasi: "Event_".
    private static Transform FindRoot(Transform t, string prefix)
    {
        while (t != null)
        {
            if (t.name.StartsWith(prefix)) return t;
            t = t.parent;
        }
        return null;
    }

    // Semua Animator di dalam objek pintu yang punya parameter Bool bernama animatorBoolName
    // (bisa di objek pintu itu sendiri atau di tiap Engsel).
    private void CollectAnimators(Transform doorRoot)
    {
        animBuffer.Clear();
        doorRoot.GetComponentsInChildren(true, scratch);
        for (int i = 0; i < scratch.Count; i++)
        {
            if (HasBool(scratch[i])) animBuffer.Add(scratch[i]);
        }
    }

    private void SetDoorAnimators(bool open)
    {
        for (int i = 0; i < animBuffer.Count; i++) animBuffer[i].SetBool(animatorBoolName, open);
    }

    private bool HasBool(Animator a)
    {
        bool has;
        if (hasBoolCache.TryGetValue(a, out has)) return has;

        has = AnimatorHasBool(a, animatorBoolName);
        hasBoolCache[a] = has;
        return has;
    }

    private static bool AnimatorHasBool(Animator a, string paramName)
    {
        if (a.runtimeAnimatorController == null) return false;
        foreach (AnimatorControllerParameter p in a.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Bool && p.name == paramName) return true;
        }
        return false;
    }

    // ---------------------------------------------------------------
    //  Event trigger
    // ---------------------------------------------------------------
    private void OnTriggerEnter(Collider other)
    {
        if (dead || finished) return;

        if (other.tag == "Exit")
        {
            finished = true;
            finishTime = Time.time - startTime;
            Debug.Log("[Player] Berhasil keluar dalam " + finishTime.ToString("0.0") + " detik, nyawa " + Mathf.CeilToInt(health));
            if (onReachedExit != null) onReachedExit.Invoke();
            return;
        }

        Transform ev = FindRoot(other.transform, "Event_");
        if (ev != null) StartEvent(ev);

        if (autoOpenAnimatorDoors) AutoDoor(other, true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (autoCloseAnimatorDoors && !dead && !finished) AutoDoor(other, false);
    }

    private void AutoDoor(Collider trigger, bool open)
    {
        if (trigger.GetComponentInParent<FireDoor>() != null) return;   // FireDoor mengurus dirinya sendiri
        Transform root = FindRoot(trigger.transform, "Pintu");
        if (root == null) return;

        CollectAnimators(root);
        SetDoorAnimators(open);
    }

    // Menyalakan event animasi: setel Bool eventBoolName = true pada semua Animator di dalam objek Event_...
    private void StartEvent(Transform eventRoot)
    {
        var animators = new List<Animator>();
        eventRoot.GetComponentsInChildren(true, animators);
        foreach (Animator a in animators)
        {
            if (!AnimatorHasBool(a, eventBoolName) || a.GetBool(eventBoolName)) continue;
            a.SetBool(eventBoolName, true);
            Debug.Log("[Player] Event dipicu: " + eventRoot.name);
        }
    }

    // ---------------------------------------------------------------
    //  Bahaya api
    // ---------------------------------------------------------------
    private void Hazard()
    {
        if (!takeFireDamage)
        {
            smoke = 0f;
            return;
        }

        smoke = FireSource.SmokeAt(transform.position + Vector3.up * 1.2f);

        float dps = 0f;
        if (FireSource.HeatAt(transform.position)) dps += heatDamagePerSecond;
        if (smoke > smokeThreshold) dps += smokeDamagePerSecond * smoke;
        if (dps <= 0f) return;

        health -= dps * Time.deltaTime;
        if (health <= 0f)
        {
            health = 0f;
            dead = true;
            Debug.Log("[Player] Tidak selamat setelah " + (Time.time - startTime).ToString("0.0") + " detik.");
            if (onDied != null) onDied.Invoke();
        }
    }

    // ---------------------------------------------------------------
    //  Kursor
    // ---------------------------------------------------------------
    private void HandleCursor()
    {
        if (EscapePressed()) LockCursor(false);
        else if (!cursorLocked && ClickPressed()) LockCursor(true);
    }

    private void LockCursor(bool on)
    {
        cursorLocked = on;
        Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !on;
    }

    // ---------------------------------------------------------------
    //  HUD sederhana
    // ---------------------------------------------------------------
    private void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontSize = 18;
            style.normal.textColor = Color.white;
        }

        float w = Screen.width;
        float h = Screen.height;

        if (smoke > 0.02f)
        {
            Color old = GUI.color;
            GUI.color = new Color(0.04f, 0.04f, 0.04f, Mathf.Clamp01(smoke * 1.2f) * 0.85f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }

        float t = finished ? finishTime : Time.time - startTime;
        GUI.Label(new Rect(20f, 14f, 400f, 30f), "Waktu: " + t.ToString("0.0") + " s", style);

        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(20f, h - 40f, 204f, 20f), Texture2D.whiteTexture);
        GUI.color = Color.Lerp(Color.red, Color.green, health / Mathf.Max(1f, maxHealth));
        GUI.DrawTexture(new Rect(22f, h - 38f, 200f * (health / Mathf.Max(1f, maxHealth)), 16f), Texture2D.whiteTexture);
        GUI.color = prev;

        GUI.Label(new Rect(w / 2f - 6f, h / 2f - 14f, 40f, 30f), "+", style);
        if (hint.Length > 0) GUI.Label(new Rect(w / 2f - 90f, h / 2f + 20f, 300f, 30f), hint, style);

        if (finished) Banner("SELAMAT! Anda keluar dalam " + finishTime.ToString("0.0") + " detik. Tekan R untuk mengulang.", w, h);
        else if (dead) Banner("Anda tidak selamat. Tekan R untuk mengulang.", w, h);

        GUI.Label(new Rect(20f, h - 70f, 800f, 28f), "WASD jalan | Shift lari | E pintu | R ulang | Esc lepas kursor", style);
    }

    private void Banner(string text, float w, float h)
    {
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(0f, h / 2f - 40f, w, 80f), Texture2D.whiteTexture);
        GUI.color = old;

        var centered = new GUIStyle(style);
        centered.alignment = TextAnchor.MiddleCenter;
        centered.fontSize = 24;
        GUI.Label(new Rect(0f, h / 2f - 40f, w, 80f), text, centered);
    }

    // ---------------------------------------------------------------
    //  Input: Input System baru atau Input Manager lama, dipilih otomatis oleh Unity
    // ---------------------------------------------------------------
    private static Vector2 ReadMove()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        Keyboard k = Keyboard.current;
        if (k == null) return Vector2.zero;
        float x = ((k.dKey.isPressed || k.rightArrowKey.isPressed) ? 1f : 0f) - ((k.aKey.isPressed || k.leftArrowKey.isPressed) ? 1f : 0f);
        float y = ((k.wKey.isPressed || k.upArrowKey.isPressed) ? 1f : 0f) - ((k.sKey.isPressed || k.downArrowKey.isPressed) ? 1f : 0f);
        return new Vector2(x, y);
#else
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
    }

    private static Vector2 ReadLook()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        Mouse m = Mouse.current;
        return m == null ? Vector2.zero : m.delta.ReadValue() * 0.1f;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
    }

    private static bool SprintHeld()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
#else
        return Input.GetKey(KeyCode.LeftShift);
#endif
    }

    private static bool InteractPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    private static bool RestartPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    private static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    private static bool ClickPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
}
