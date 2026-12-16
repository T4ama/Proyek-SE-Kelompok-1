// Memindah scene saat pintu dibuka. Pasang pada objek pintu (yang namanya berawalan "Pintu", sama seperti
// yang dikenali SimplePlayer). Pintu dianimasikan lewat Animator buatan sendiri: Animator (di objek ini atau
// di anak-anaknya, mis. tiap engsel) yang punya parameter Bool bernama animatorBoolName ("Open").
// SimplePlayer menyetel parameter ini saat tombol E ditekan, sehingga tidak perlu skrip lain untuk pintunya.
//
// Setelah pintu terbuka selama loadDelay detik, layar memudar dan scene tujuan dimuat lewat SceneTransition.
// Bila pintu ditutup lagi sebelum itu, perpindahan dibatalkan.
//
// Cara lain tanpa Bool: tambahkan Animation Event di frame akhir animasi buka pintu dan panggil fungsi Go().
// Animation Event hanya memanggil komponen di GameObject yang memegang Animator, jadi pasang SceneDoor di
// objek yang sama dengan Animator tersebut. Go() juga bisa dihubungkan ke UnityEvent mana pun.

using System.Collections.Generic;
using UnityEngine;

public class SceneDoor : MonoBehaviour
{
    [Tooltip("Nama scene tujuan. Harus terdaftar di File > Build Settings.")]
    public string targetScene = "SimulationRoom";

    [Tooltip("Jeda (detik) antara pintu mulai terbuka dan layar mulai memudar.")]
    public float loadDelay = 0.7f;

    public float fadeOut = 0.6f;
    public float fadeIn = 0.8f;

    [Header("Pintu Animator")]
    [Tooltip("Parameter Bool pada Animator pintu. Samakan dengan SimplePlayer > Animator Bool Name.")]
    public string animatorBoolName = "Open";

    private readonly List<Animator> animators = new List<Animator>();
    private float openedAt = -1f;
    private bool triedThisOpen;
    private bool going;
    private bool warned;

    private void Start()
    {
        FindAnimators();
    }

    private void Update()
    {
        if (going) return;

        if (!IsDoorOpen())
        {
            openedAt = -1f;
            triedThisOpen = false;
            return;
        }

        if (openedAt < 0f)
        {
            openedAt = Time.time;
            return;
        }

        if (!triedThisOpen && Time.time - openedAt >= loadDelay)
        {
            triedThisOpen = true;
            Go();
        }
    }

    // Pindah scene sekarang, tanpa menunggu pintu. Bisa dipanggil dari Animation Event atau UnityEvent.
    public void Go()
    {
        if (going) return;
        going = SceneTransition.Go(targetScene, fadeOut, fadeIn);
    }

    private bool IsDoorOpen()
    {
        for (int i = 0; i < animators.Count; i++)
        {
            if (animators[i] != null && animators[i].GetBool(animatorBoolName)) return true;
        }

        if (animators.Count == 0 && !warned)
        {
            warned = true;
            Debug.LogWarning("[SceneDoor] '" + name + "': tidak ada Animator dengan Bool '" + animatorBoolName +
                             "'. Pakai Animation Event / UnityEvent yang memanggil Go(), atau periksa nama parameternya.", this);
        }
        return false;
    }

    private void FindAnimators()
    {
        animators.Clear();
        Animator[] all = GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (HasBool(all[i], animatorBoolName)) animators.Add(all[i]);
        }
    }

    private static bool HasBool(Animator a, string paramName)
    {
        if (a.runtimeAnimatorController == null) return false;
        foreach (AnimatorControllerParameter p in a.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Bool && p.name == paramName) return true;
        }
        return false;
    }
}
