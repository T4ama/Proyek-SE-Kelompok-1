
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class PemainDesktop : MonoBehaviour
{
    [SerializeField] Transform kepala;
    [SerializeField] float kecepatan = 1.4f;
    [SerializeField] float pengaliLari = 2f;
    [SerializeField] float kepekaanMouse = 2f;

    [Header("Pengaruh kondisi")]
    [SerializeField] KondisiPemain kondisi;
    [SerializeField] float pengaliPanik = 1.3f;
    [SerializeField] float pengaliRagu = 0.6f;

    [Header("Titik awal")]
    [SerializeField] bool pindahKeStartPoint = true;

    [Header("Dorong objek")]
    [SerializeField] bool dorongObjek = true;
    [SerializeField] float gayaDorong = 80f;

    [Header("Pintu")]
    [SerializeField] float jarakInteraksi = 2.2f;
    [SerializeField] string namaBoolPintu = "Open";

    [Header("Event animasi")]
    [SerializeField] string namaBoolEvent = "Mulai";

    [Header("Bahaya api")]
    [SerializeField] bool terkenaDamageApi = true;
    [SerializeField] float nyawaMaks = 100f;
    [SerializeField] float damagePanasPerDetik = 30f;
    [SerializeField] float damageAsapPerDetik = 10f;
    [SerializeField, Range(0f, 1f)] float batasAsap = 0.2f;

    [Header("Tampilan di layar (OnGUI)")]
    [SerializeField] bool tampilkanPetunjuk = true;
    [SerializeField] bool tampilkanHud = false;

    [Header("Event")]
    public UnityEvent saatSampaiKeluar;
    public UnityEvent saatMati;

    public static event System.Action OnAnyRestart;

    public float Nyawa { get { return nyawa; } }
    public float NyawaMaks { get { return nyawaMaks; } }
    public float WaktuBerjalan { get { return selesai ? waktuSelesai : Time.time - waktuMulai; } }
    public bool Mati { get { return mati; } }
    public bool Selesai { get { return selesai; } }

    CharacterController pengendali;
    float sudutAtasBawah;
    float lajuSekarang;
    float nyawa;
    float asap;
    float waktuMulai;
    float waktuSelesai;
    bool selesai;
    bool mati;
    string petunjuk = "";
    Vector3 posisiAwal;
    float yawAwal;
    GUIStyle gaya;

    readonly List<Animator> animPintu = new List<Animator>();
    readonly List<Animator> sementara = new List<Animator>();
    readonly Dictionary<Animator, bool> cacheBool = new Dictionary<Animator, bool>();

    void Awake()
    {
        pengendali = GetComponent<CharacterController>();

        if (gameObject.tag == "Untagged")
            gameObject.tag = "Player";

        if (kepala == null)
        {
            Camera kam = GetComponentInChildren<Camera>();
            if (kam != null)
                kepala = kam.transform;
        }

        Behaviour lama = GetComponent("SimplePlayer") as Behaviour;

        if (lama != null && lama.enabled)
        {
            lama.enabled = false;
            Debug.LogWarning("[PemainDesktop] SimplePlayer dinonaktifkan agar tidak bentrok.");
        }

        nyawa = nyawaMaks;
    }

    void Start()
    {
        posisiAwal = transform.position;
        yawAwal = transform.eulerAngles.y;

        if (pindahKeStartPoint)
        {
            string namaScene = SceneManager.GetActiveScene().name;

            if (namaScene == "Simulation Room")
            {
                GameObject parentSpawn = GameObject.Find("RandomSpawnPoints");

                if (parentSpawn != null && parentSpawn.transform.childCount > 0)
                {
                    int index = Random.Range(0, parentSpawn.transform.childCount);
                    Transform titikSpawn = parentSpawn.transform.GetChild(index);

                    posisiAwal = titikSpawn.position + Vector3.up * 0.05f;
                    yawAwal = titikSpawn.eulerAngles.y;

                    Debug.Log("[PemainDesktop] Spawn acak: " + titikSpawn.name);
                }
                else
                {
                    Debug.LogError("[PemainDesktop] RandomSpawnPoints tidak ditemukan atau kosong!");
                }
            }
            else
            {
                GameObject sp = GameObject.Find("StartPoint");

                if (sp != null)
                {
                    posisiAwal = sp.transform.position + Vector3.up * 0.05f;
                    yawAwal = sp.transform.eulerAngles.y;
                }
                else
                {
                    Debug.LogError("[PemainDesktop] StartPoint tidak ditemukan!");
                }
            }
        }

        UlangiDariAwal();
        Cursor.lockState = CursorLockMode.Locked;
    }

    float PengaliKondisi()
    {
        if (kondisi == null) return 1f;

        switch (kondisi.Sekarang)
        {
            case KondisiPemain.Kondisi.Panik:
                return pengaliPanik;

            case KondisiPemain.Kondisi.RaguRagu:
                return pengaliRagu;

            default:
                return 1f;
        }
    }

    void Update()
    {
        if (TekanUlang())
        {
            UlangiDariAwal();

            if (OnAnyRestart != null)
                OnAnyRestart();
        }

        if (TekanEsc())
            Cursor.lockState = CursorLockMode.None;
        else if (TekanKlik())
            Cursor.lockState = CursorLockMode.Locked;

        petunjuk = "";
        lajuSekarang = 0f;

        if (mati || selesai) return;

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 lihat = BacaLihat() * kepekaanMouse;

            transform.Rotate(0f, lihat.x, 0f);

            sudutAtasBawah = Mathf.Clamp(
                sudutAtasBawah - lihat.y, -80f, 80f);

            if (kepala != null)
                kepala.localEulerAngles =
                    new Vector3(sudutAtasBawah, 0f, 0f);

            Vector2 gerak = BacaGerak();

            Vector3 arah =
                transform.right * gerak.x +
                transform.forward * gerak.y;

            float laju = kecepatan * PengaliKondisi();

            if (LariDitahan())
                laju *= pengaliLari;

            lajuSekarang =
                gerak.sqrMagnitude > 0.0001f ? laju : 0f;

            pengendali.SimpleMove(arah * laju);

            Interaksi();
        }

        BahayaApi();
    }

    // ULANG DARI AWAL

    void UlangiDariAwal()
    {
        pengendali.enabled = false;

        transform.position = posisiAwal;
        transform.rotation = Quaternion.Euler(0f, yawAwal, 0f);

        pengendali.enabled = true;

        sudutAtasBawah = 0f;

        if (kepala != null)
            kepala.localRotation = Quaternion.identity;

        nyawa = nyawaMaks;
        asap = 0f;
        mati = false;
        selesai = false;
        waktuMulai = Time.time;
    }

    // DORONG OBJEK

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!dorongObjek || lajuSekarang <= 0f) return;

        Rigidbody badan = hit.collider.attachedRigidbody;

        if (badan == null || badan.isKinematic) return;
        if (hit.moveDirection.y < -0.3f) return;

        Vector3 arah = new Vector3(
            hit.moveDirection.x, 0f, hit.moveDirection.z);

        if (arah.sqrMagnitude < 0.0001f) return;

        arah.Normalize();

        Vector3 titik = new Vector3(
            hit.point.x,
            badan.worldCenterOfMass.y,
            hit.point.z);

        float gaya = gayaDorong *
            (lajuSekarang / Mathf.Max(0.1f, kecepatan));

        badan.AddForceAtPosition(
            arah * gaya * Time.deltaTime,
            titik,
            ForceMode.Impulse);
    }

    // INTERAKSI PINTU

    void Interaksi()
    {
        Transform mata = kepala != null ? kepala : transform;

        RaycastHit hit;

        if (!Physics.Raycast(
            mata.position,
            mata.forward,
            out hit,
            jarakInteraksi,
            ~0,
            QueryTriggerInteraction.Ignore))
            return;

        Transform akar = CariAkar(hit.collider.transform, "Pintu");

        if (akar == null) return;

        KumpulkanAnimator(akar);

        if (animPintu.Count == 0) return;

        bool terbuka = animPintu[0].GetBool(namaBoolPintu);

        petunjuk = "[E] " + (terbuka ? "Tutup" : "Buka") + " pintu";

        if (TekanInteraksi())
            AturPintu(!terbuka);
    }

    static Transform CariAkar(Transform t, string awalan)
    {
        while (t != null)
        {
            if (t.name.StartsWith(awalan))
                return t;

            t = t.parent;
        }

        return null;
    }

    void KumpulkanAnimator(Transform akarPintu)
    {
        animPintu.Clear();

        akarPintu.GetComponentsInChildren<Animator>(true, sementara);

        for (int i = 0; i < sementara.Count; i++)
        {
            if (PunyaBool(sementara[i], namaBoolPintu))
                animPintu.Add(sementara[i]);
        }
    }

    void AturPintu(bool buka)
    {
        for (int i = 0; i < animPintu.Count; i++)
            animPintu[i].SetBool(namaBoolPintu, buka);
    }

    bool PunyaBool(Animator a, string nama)
    {
        if (a == null) return false;

        bool ada;

        if (cacheBool.TryGetValue(a, out ada))
            return ada;

        ada = AnimatorPunyaBool(a, nama);
        cacheBool[a] = ada;

        return ada;
    }

    static bool AnimatorPunyaBool(Animator a, string nama)
    {
        if (a == null || a.runtimeAnimatorController == null)
            return false;

        foreach (AnimatorControllerParameter p in a.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Bool &&
                p.name == nama)
                return true;
        }

        return false;
    }

    // TRIGGER: KELUAR DAN EVENT

    void OnTriggerEnter(Collider lain)
    {
        if (mati || selesai) return;

        if (lain.tag == "Exit")
        {
            selesai = true;
            waktuSelesai = Time.time - waktuMulai;

            Debug.Log("[PemainDesktop] Berhasil keluar dalam " +
                waktuSelesai.ToString("0.0") +
                " detik, nyawa " + Mathf.CeilToInt(nyawa));

            if (saatSampaiKeluar != null)
                saatSampaiKeluar.Invoke();

            return;
        }

        Transform ev = CariAkar(lain.transform, "Event_");

        if (ev != null)
            MulaiEvent(ev);
    }

    void MulaiEvent(Transform akarEvent)
    {
        List<Animator> daftar = new List<Animator>();

        akarEvent.GetComponentsInChildren<Animator>(true, daftar);

        foreach (Animator a in daftar)
        {
            if (!AnimatorPunyaBool(a, namaBoolEvent)) continue;
            if (a.GetBool(namaBoolEvent)) continue;

            a.SetBool(namaBoolEvent, true);

            Debug.Log("[PemainDesktop] Event dipicu: " + akarEvent.name);
        }
    }

    // BAHAYA API DAN ASAP

    void BahayaApi()
    {
        if (!terkenaDamageApi)
        {
            asap = 0f;
            return;
        }

        asap = FireSource.SmokeAt(
            transform.position + Vector3.up * 1.2f);

        float dps = 0f;

        if (FireSource.HeatAt(transform.position))
            dps += damagePanasPerDetik;

        if (asap > batasAsap)
            dps += damageAsapPerDetik * asap;

        if (dps <= 0f) return;

        nyawa -= dps * Time.deltaTime;

        if (nyawa <= 0f)
        {
            nyawa = 0f;
            mati = true;

            Debug.Log("[PemainDesktop] Tidak selamat setelah " +
                (Time.time - waktuMulai).ToString("0.0") +
                " detik.");

            if (saatMati != null)
                saatMati.Invoke();
        }
    }

    // TAMPILAN DI LAYAR

    void OnGUI()
    {
        if (!tampilkanPetunjuk && !tampilkanHud) return;

        if (gaya == null)
        {
            gaya = new GUIStyle(GUI.skin.label);
            gaya.fontSize = 18;
            gaya.normal.textColor = Color.white;
        }

        float w = Screen.width;
        float h = Screen.height;

        if (tampilkanPetunjuk)
        {
            if (asap > 0.02f)
            {
                Color lamaAsap = GUI.color;

                GUI.color = new Color(
                    0.04f, 0.04f, 0.04f,
                    Mathf.Clamp01(asap * 1.2f) * 0.85f);

                GUI.DrawTexture(
                    new Rect(0f, 0f, w, h),
                    Texture2D.whiteTexture);

                GUI.color = lamaAsap;
            }

            if (petunjuk.Length > 0)
                GUI.Label(
                    new Rect(w / 2f - 90f, h / 2f + 20f, 300f, 30f),
                    petunjuk,
                    gaya);

            if (selesai)
                Spanduk(
                    "SELAMAT! Anda keluar dalam " +
                    waktuSelesai.ToString("0.0") +
                    " detik. Tekan R untuk mengulang.", w, h);
            else if (mati)
                Spanduk(
                    "Anda tidak selamat. Tekan R untuk mengulang.", w, h);
        }

        if (tampilkanHud)
        {
            GUI.Label(
                new Rect(20f, 14f, 400f, 30f),
                "Waktu: " + WaktuBerjalan.ToString("0.0") + " s",
                gaya);

            float rasio = nyawa / Mathf.Max(1f, nyawaMaks);
            Color lama = GUI.color;

            GUI.color = new Color(0f, 0f, 0f, 0.6f);

            GUI.DrawTexture(
                new Rect(20f, h - 40f, 204f, 20f),
                Texture2D.whiteTexture);

            GUI.color = Color.Lerp(Color.red, Color.green, rasio);

            GUI.DrawTexture(
                new Rect(22f, h - 38f, 200f * rasio, 16f),
                Texture2D.whiteTexture);

            GUI.color = lama;

            GUI.Label(
                new Rect(20f, h - 70f, 800f, 28f),
                "WASD jalan | Shift lari | E pintu | R ulang | Esc lepas kursor",
                gaya);
        }
    }

    void Spanduk(string teks, float w, float h)
    {
        Color lama = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.7f);

        GUI.DrawTexture(
            new Rect(0f, h / 2f - 40f, w, 80f),
            Texture2D.whiteTexture);

        GUI.color = lama;

        GUIStyle tengah = new GUIStyle(gaya);
        tengah.alignment = TextAnchor.MiddleCenter;
        tengah.fontSize = 24;

        GUI.Label(
            new Rect(0f, h / 2f - 40f, w, 80f),
            teks,
            tengah);
    }

    // INPUT SYSTEM

    static Vector2 BacaGerak()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        Keyboard k = Keyboard.current;

        if (k == null) return Vector2.zero;

        float x =
            ((k.dKey.isPressed || k.rightArrowKey.isPressed) ? 1f : 0f) -
            ((k.aKey.isPressed || k.leftArrowKey.isPressed) ? 1f : 0f);

        float y =
            ((k.wKey.isPressed || k.upArrowKey.isPressed) ? 1f : 0f) -
            ((k.sKey.isPressed || k.downArrowKey.isPressed) ? 1f : 0f);

        return new Vector2(x, y);
#else
        return new Vector2(
            Input.GetAxis("Horizontal"),
            Input.GetAxis("Vertical"));
#endif
    }

    static Vector2 BacaLihat()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        Mouse m = Mouse.current;

        return m == null
            ? Vector2.zero
            : m.delta.ReadValue() * 0.1f;
#else
        return new Vector2(
            Input.GetAxis("Mouse X"),
            Input.GetAxis("Mouse Y"));
#endif
    }

    static bool LariDitahan()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null &&
            Keyboard.current.leftShiftKey.isPressed;
#else
        return Input.GetKey(KeyCode.LeftShift);
#endif
    }

    static bool TekanInteraksi()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    static bool TekanUlang()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    static bool TekanEsc()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    static bool TekanKlik()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
}
