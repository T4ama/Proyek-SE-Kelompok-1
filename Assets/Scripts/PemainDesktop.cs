using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// Pengali kondisi netral agar prediksi AI tidak mengubah fitur kecepatan.
//
// Kontrol: WASD/panah = jalan, Shift = lari, mouse = melihat, E = buka/tutup pintu,
//          R = ulangi dari titik awal, Esc = lepas kursor, klik kiri = kunci kursor lagi.
//
// Event yang dipicu:
//   - Benda ber-Rigidbody (kursi, kardus, tas) bergeser saat didorong pemain (dorongObjek, gayaDorong).
//   - ExitZone (trigger bertag "Exit") -> pemain dianggap selamat, UnityEvent saatSampaiKeluar dipanggil.
//   - Trigger di dalam objek bernama "Event_..." menyetel parameter Bool "Mulai"
//     pada Animator objek itu menjadi true, sehingga animasi event berjalan.
//   - Zona panas dan asap dari FireSource mengurangi nyawa; nyawa habis -> UnityEvent saatMati dipanggil.
//     Asap juga menggelapkan layar sesuai kepekatannya.
//
// Pintu hanya terbuka/tertutup saat pemain menekan E sambil menghadap pintunya.
// Jangan aktifkan SimplePlayer bersamaan dengan skrip ini.
[RequireComponent(typeof(CharacterController))]
public class PemainDesktop : MonoBehaviour
{
    [SerializeField] Transform kepala;          // tinggi 1.6 m
    [SerializeField] float kecepatan = 1.7f;
    [SerializeField] float pengaliLari = 2.6f / 1.7f;
    [SerializeField] float kepekaanMouse = 2f;

    [Header("Pengaruh kondisi")]
    [SerializeField] KondisiPemain kondisi;     // seret objek Pemain
    [SerializeField] float pengaliPanik = 1f;
    [SerializeField] float pengaliRagu = 1f;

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
    [SerializeField] bool tampilkanPetunjuk = true;   // tulisan [E] Buka pintu, asap gelap, spanduk selamat/mati
    [SerializeField] bool tampilkanHud = false;       // waktu, bar nyawa, daftar tombol (matikan kalau sudah pakai panel sendiri)

    [Header("Event")]
    public UnityEvent saatSampaiKeluar;
    public UnityEvent saatMati;

    // Dipanggil setiap kali pemain menekan tombol ulang (R).
    public static event System.Action OnAnyRestart;

    // Untuk dibaca panel UI lain (PanelKondisi).
    public float Nyawa { get { return nyawa; } }
    public float NyawaMaks { get { return nyawaMaks; } }
    public float WaktuBerjalan => waktu.Berjalan;
    public float SisaWaktu => waktu.SisaWaktu;
    public bool TerkenaPanas { get; private set; }
    public bool DiSimulasi => gameObject.scene.name == "Simulation Room";
    public bool Mati { get { return mati; } }
    public bool Selesai { get { return selesai; } }

    CharacterController pengendali;
    TelemetryExtractor telemetri;
    float sudutAtasBawah;
    float lajuSekarang;
    float nyawa;
    float asap;
    [SerializeField] WaktuPermainan waktu = new WaktuPermainan();
    bool waktuHabis;
    bool memuatUlang;
    SceneLoader kembali;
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
        telemetri = GetComponent<TelemetryExtractor>();

        if (gameObject.tag == "Untagged")
            gameObject.tag = "Player";

        // Cadangan kalau slot kepala kosong: pakai kamera anak.
        if (kepala == null)
        {
            Camera kam = GetComponentInChildren<Camera>();
            if (kam != null) kepala = kam.transform;
        }

        // Cegah dua pengendali pemain aktif bersamaan.
        Behaviour lama = GetComponent("SimplePlayer") as Behaviour;
        if (lama != null && lama.enabled)
        {
            lama.enabled = false;
            Debug.LogWarning("[PemainDesktop] SimplePlayer pada objek ini dinonaktifkan agar tidak bentrok.");
        }

        nyawa = nyawaMaks;
    }

    void Start()
    {
        posisiAwal = transform.position;
        yawAwal = transform.eulerAngles.y;

        if (pindahKeStartPoint)
        {
            if (DiSimulasi)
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
        if (kondisi == null) return 1f;   // kalau slot kosong, jalan normal
        switch (kondisi.Sekarang)
        {
            case KondisiPemain.Kondisi.Panik:    return pengaliPanik;
            case KondisiPemain.Kondisi.RaguRagu: return pengaliRagu;
            default:                             return 1f;
        }
    }

    void Update()
    {
        if (memuatUlang) return;
        if (TekanUlang())
        {
            if (DiSimulasi)
            {
                // Muat ulang juga pintu, api, objek fisika dan pemilihan spawn.
                UlangiSimulasi();
                return;
            }
            UlangiDariAwal();
            if (OnAnyRestart != null) OnAnyRestart();
            if (kondisi != null) kondisi.ResetKondisi();
        }

        if (!mati && !selesai && DiSimulasi && SisaWaktu <= 0f)
            Gagal(true);

        if (TekanEsc()) Cursor.lockState = CursorLockMode.None;
        else if (TekanKlik()) Cursor.lockState = CursorLockMode.Locked;

        petunjuk = "";
        lajuSekarang = 0f;

        if (mati || selesai || Cursor.lockState != CursorLockMode.Locked)
        {
            if (telemetri != null) telemetri.ResetWindow();
            // Pulihkan sudut dasar sebelum GoyahKamera berjalan di LateUpdate.
            if (kepala != null) kepala.localRotation = Quaternion.Euler(sudutAtasBawah, 0f, 0f);
            if (mati || selesai) return;
        }
        else
        {
            // Menoleh kiri-kanan (badan) dan atas-bawah (kepala)
            Vector2 lihat = BacaLihat() * kepekaanMouse;
            float sudutSebelum = sudutAtasBawah;
            transform.Rotate(0f, lihat.x, 0f);
            sudutAtasBawah = Mathf.Clamp(sudutAtasBawah - lihat.y, -80f, 80f);
            if (kepala != null)
                kepala.localEulerAngles = new Vector3(sudutAtasBawah, 0f, 0f);

            // Arah jalan dari WASD
            Vector2 gerak = BacaGerak();
            Vector3 arah = transform.right * gerak.x + transform.forward * gerak.y;
            if (arah.sqrMagnitude > 1f) arah.Normalize();

            // Kecepatan akhir = dasar x lari (Shift) x kondisi
            float laju = kecepatan * PengaliKondisi();
            if (LariDitahan()) laju *= pengaliLari;

            lajuSekarang = gerak.sqrMagnitude > 0.0001f ? laju : 0f;

            Vector3 posisiSebelum = transform.position;
            pengendali.SimpleMove(arah * laju);
            if (telemetri != null)
            {
                var putaran = new Vector2(lihat.x, sudutAtasBawah - sudutSebelum);
                telemetri.RecordFrame(transform.position - posisiSebelum, putaran);
            }

            Interaksi();
        }

        BahayaApi();
    }

    // ---------------------------------------------------------------
    //  ULANG DARI AWAL
    // ---------------------------------------------------------------

    void UlangiSimulasi()
    {
        memuatUlang = SceneTransition.Go(gameObject.scene.name);
        if (memuatUlang) OnAnyRestart?.Invoke();
    }

    void UlangiDariAwal()
    {
        if (telemetri != null) telemetri.ResetWindow();
        pengendali.enabled = false;
        transform.position = posisiAwal;
        transform.rotation = Quaternion.Euler(0f, yawAwal, 0f);
        pengendali.enabled = true;

        sudutAtasBawah = 0f;
        if (kepala != null) kepala.localRotation = Quaternion.identity;

        nyawa = nyawaMaks;
        asap = 0f;
        mati = false;
        selesai = false;
        waktuHabis = false;
        TerkenaPanas = false;
        waktu.Ulang();
    }

    // ---------------------------------------------------------------
    //  DORONG OBJEK
    // ---------------------------------------------------------------

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!dorongObjek || lajuSekarang <= 0f) return;

        Rigidbody badan = hit.collider.attachedRigidbody;
        if (badan == null || badan.isKinematic) return;
        if (hit.moveDirection.y < -0.3f) return;

        Vector3 arah = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
        if (arah.sqrMagnitude < 0.0001f) return;
        arah.Normalize();

        Vector3 titik = new Vector3(hit.point.x, badan.worldCenterOfMass.y, hit.point.z);
        float gaya = gayaDorong * (lajuSekarang / Mathf.Max(0.1f, kecepatan));

        badan.AddForceAtPosition(arah * gaya * Time.deltaTime, titik, ForceMode.Impulse);
    }

    // ---------------------------------------------------------------
    //  INTERAKSI PINTU (hanya dengan tombol E)
    // ---------------------------------------------------------------

    void Interaksi()
    {
        Transform mata = kepala != null ? kepala : transform;

        RaycastHit hit;
        if (!Physics.Raycast(mata.position, mata.forward, out hit, jarakInteraksi,
                             ~0, QueryTriggerInteraction.Ignore))
            return;

        Transform akar = CariAkar(hit.collider.transform, "Pintu");
        if (akar == null) return;

        KumpulkanAnimator(akar);
        if (animPintu.Count == 0) return;

        bool terbuka = animPintu[0].GetBool(namaBoolPintu);
        if (gameObject.scene.name == "Safepoint" && akar.GetComponentInParent<SceneDoor>() != null)
            petunjuk = terbuka ? "" : "Tekan E untuk memulai simulasi";
        else if (DiSimulasi)
            petunjuk = "[E] " + (terbuka ? "Tutup" : "Buka") + " pintu";

        if (TekanInteraksi())
            AturPintu(!terbuka);
    }

    static Transform CariAkar(Transform t, string awalan)
    {
        while (t != null)
        {
            if (t.name.StartsWith(awalan)) return t;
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
        if (cacheBool.TryGetValue(a, out ada)) return ada;

        ada = AnimatorPunyaBool(a, nama);
        cacheBool[a] = ada;
        return ada;
    }

    static bool AnimatorPunyaBool(Animator a, string nama)
    {
        if (a == null || a.runtimeAnimatorController == null) return false;

        foreach (AnimatorControllerParameter p in a.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Bool && p.name == nama)
                return true;
        }
        return false;
    }

    // ---------------------------------------------------------------
    //  TRIGGER: KELUAR DAN EVENT
    // ---------------------------------------------------------------

    void OnTriggerEnter(Collider lain)
    {
        if (mati || selesai || memuatUlang) return;

        if (lain.tag == "Exit")
        {
            selesai = true;
            waktu.Hentikan();
            TerkenaPanas = false;
            Debug.Log("[PemainDesktop] Berhasil keluar dalam " + WaktuBerjalan.ToString("0.0") +
                      " detik, nyawa " + Mathf.CeilToInt(nyawa));
            if (saatSampaiKeluar != null) saatSampaiKeluar.Invoke();
            return;
        }

        Transform ev = CariAkar(lain.transform, "Event_");
        if (ev != null) MulaiEvent(ev);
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

    // ---------------------------------------------------------------
    //  BAHAYA API DAN ASAP
    // ---------------------------------------------------------------

    void BahayaApi()
    {
        TerkenaPanas = false;
        if (selesai || !terkenaDamageApi)
        {
            asap = 0f;
            return;
        }

        asap = FireSource.SmokeAt(transform.position + Vector3.up * 1.2f);

        float dps = 0f;
        TerkenaPanas = FireSource.HeatAt(transform.position);
        if (TerkenaPanas) dps += damagePanasPerDetik;
        if (asap > batasAsap) dps += damageAsapPerDetik * asap;
        if (dps <= 0f) return;

        nyawa -= dps * Time.deltaTime;
        if (nyawa <= 0f)
        {
            nyawa = 0f;
            Gagal(false);
        }
    }

    void Gagal(bool kehabisanWaktu)
    {
        waktu.Hentikan();
        waktuHabis = kehabisanWaktu;
        TerkenaPanas = false;
        mati = true;
        saatMati?.Invoke();
        // Ambil jeda dari pemuat Safepoint yang terhubung di Inspector.
        if (DiSimulasi && saatMati != null)
        {
            for (int i = 0; i < saatMati.GetPersistentEventCount(); i++)
                if (saatMati.GetPersistentTarget(i) is SceneLoader loader && loader.SisaJeda > 0f)
                {
                    kembali = loader;
                    break;
                }
        }
    }

    // ---------------------------------------------------------------
    //  TAMPILAN DI LAYAR
    // ---------------------------------------------------------------

    void OnGUI()
    {
        if (!DiSimulasi)
        {
            if (tampilkanPetunjuk && petunjuk.Length > 0 && !SceneTransition.IsBusy)
            {
                if (gaya == null)
                    gaya = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
                GUI.Box(new Rect(Screen.width / 2f - 160f, Screen.height / 2f + 20f, 320f, 42f), petunjuk, gaya);
            }
            return;
        }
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
            // Asap menggelapkan layar
            if (asap > 0.02f)
            {
                Color lamaAsap = GUI.color;
                GUI.color = new Color(0.04f, 0.04f, 0.04f, Mathf.Clamp01(asap * 1.2f) * 0.85f);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
                GUI.color = lamaAsap;
            }

            if (petunjuk.Length > 0)
                GUI.Label(new Rect(w / 2f - 90f, h / 2f + 20f, 300f, 30f), petunjuk, gaya);

            if (selesai)
                Spanduk("SELAMAT! Anda keluar dalam " + WaktuBerjalan.ToString("0.0") +
                        " detik. Tekan R untuk mengulang.", w, h);
            else if (mati)
            {
                string pesan = waktuHabis ? "Waktu habis." : "Anda tidak selamat.";
                if (kembali != null && kembali.SisaJeda > 0f)
                    pesan += $" Kembali ke Safepoint dalam {Mathf.CeilToInt(kembali.SisaJeda)} detik.";
                Spanduk(pesan + " Tekan R untuk mengulang.", w, h);
            }
        }

        if (tampilkanHud)
        {
            GUI.Label(new Rect(20f, 14f, 400f, 30f),
                      "Waktu: " + WaktuBerjalan.ToString("0.0") + " s", gaya);

            float rasio = nyawa / Mathf.Max(1f, nyawaMaks);
            Color lama = GUI.color;

            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(20f, h - 40f, 204f, 20f), Texture2D.whiteTexture);

            GUI.color = Color.Lerp(Color.red, Color.green, rasio);
            GUI.DrawTexture(new Rect(22f, h - 38f, 200f * rasio, 16f), Texture2D.whiteTexture);

            GUI.color = lama;

            GUI.Label(new Rect(20f, h - 70f, 800f, 28f),
                      "WASD jalan | Shift lari | E pintu | R ulang | Esc lepas kursor", gaya);
        }
    }

    void Spanduk(string teks, float w, float h)
    {
        Color lama = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(0f, h / 2f - 40f, w, 80f), Texture2D.whiteTexture);
        GUI.color = lama;

        GUIStyle tengah = new GUIStyle(gaya);
        tengah.alignment = TextAnchor.MiddleCenter;
        tengah.fontSize = Mathf.Clamp(Mathf.FloorToInt(w / 45f), 14, 24);
        tengah.wordWrap = true;
        GUI.Label(new Rect(0f, h / 2f - 40f, w, 80f), teks, tengah);
    }

    // ---------------------------------------------------------------
    //  INPUT: INPUT SYSTEM BARU ATAU INPUT MANAGER LAMA
    // ---------------------------------------------------------------

    static Vector2 BacaGerak()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        Keyboard k = Keyboard.current;
        if (k == null) return Vector2.zero;

        float x = ((k.dKey.isPressed || k.rightArrowKey.isPressed) ? 1f : 0f) -
                  ((k.aKey.isPressed || k.leftArrowKey.isPressed) ? 1f : 0f);
        float y = ((k.wKey.isPressed || k.upArrowKey.isPressed) ? 1f : 0f) -
                  ((k.sKey.isPressed || k.downArrowKey.isPressed) ? 1f : 0f);
        return new Vector2(x, y);
#else
        return new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
#endif
    }

    static Vector2 BacaLihat()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        Mouse m = Mouse.current;
        return m == null ? Vector2.zero : m.delta.ReadValue() * 0.1f;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
    }

    static bool LariDitahan()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
#else
        return Input.GetKey(KeyCode.LeftShift);
#endif
    }

    static bool TekanInteraksi()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    static bool TekanUlang()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    static bool TekanEsc()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    static bool TekanKlik()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
}
