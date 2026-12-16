// Pemuat scene sederhana untuk dihubungkan ke UnityEvent di Inspector. Contoh untuk kembali ke safepoint
// setelah simulasi selesai: di scene Simulation Room, tambahkan komponen ini pada objek mana pun
// (sceneName = nama scene safepoint, delay = 4), lalu pada komponen SimplePlayer seret objek itu ke
// "On Reached Exit" dan "On Died" dan pilih SceneLoader > Load().
// Jeda delay memberi waktu agar spanduk "SELAMAT" / "Anda tidak selamat" terbaca.
//
// Bila pemain menekan R (ulangi) selama jeda, perpindahan dibatalkan dan simulasi diulang di scene ini.

using System.Collections;
using UnityEngine;

public class SceneLoader : MonoBehaviour
{
    public string sceneName = "SafeRoom";
    public float delay = 0f;

    private Coroutine routine;
    private float waktuPindah;
    public float SisaJeda => routine == null ? 0f : Mathf.Max(0f, waktuPindah - Time.time);

    private void OnEnable()
    {
        SimplePlayer.OnAnyRestart += Cancel;
        PemainDesktop.OnAnyRestart += Cancel;
    }

    private void OnDisable()
    {
        SimplePlayer.OnAnyRestart -= Cancel;
        PemainDesktop.OnAnyRestart -= Cancel;
    }

    // Memuat sceneName setelah delay detik.
    public void Load()
    {
        LoadScene(sceneName);
    }

    // Memuat scene lain; bisa dipanggil dari UnityEvent yang punya argumen string.
    public void LoadScene(string name)
    {
        if (routine != null) return;
        waktuPindah = Time.time + delay;
        routine = StartCoroutine(Run(name));
    }

    // Membatalkan perpindahan yang masih menunggu delay. Dipanggil otomatis saat pemain menekan R.
    public void Cancel()
    {
        if (routine == null) return;
        StopCoroutine(routine);
        routine = null;
    }

    private IEnumerator Run(string name)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        SceneTransition.Go(name);
        routine = null;
    }
}
