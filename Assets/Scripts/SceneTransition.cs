// Pindah scene dengan efek layar memudar (hitam), tanpa perlu dipasang manual di scene mana pun.
// Objek pengelolanya dibuat otomatis saat pertama dipanggil dan tetap hidup antar scene (DontDestroyOnLoad),
// sehingga layar bisa memudar keluar di scene lama lalu memudar masuk di scene baru.
//
// Dari skrip lain:
//   SceneTransition.Go("SimulationRoom");
//   SceneTransition.Go("SafeRoom", 0.5f, 1f);   // lama fade keluar, lama fade masuk (detik)
//
// Scene tujuan harus sudah ada di File > Build Settings (Scenes In Build). Bila belum, pesan galat
// ditampilkan di layar dan di Console, dan scene tidak dipindah.

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransition : MonoBehaviour
{
    private static SceneTransition instance;

    public static bool IsBusy { get { return instance != null && instance.busy; } }

    public static bool Go(string sceneName)
    {
        return Go(sceneName, 0.6f, 0.8f);
    }

    // Mengembalikan false bila perpindahan tidak dimulai (scene tidak ada di Build Settings, atau sedang pindah).
    public static bool Go(string sceneName, float fadeOut, float fadeIn)
    {
        Ensure();
        if (instance.busy) return false;

        if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            string msg = "Scene '" + sceneName + "' tidak bisa dimuat. Tambahkan ke File > Build Settings > Scenes In Build.";
            Debug.LogError("[SceneTransition] " + msg);
            instance.ShowError(msg);
            return false;
        }

        instance.StartCoroutine(instance.Run(sceneName, fadeOut, fadeIn));
        return true;
    }

    private static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("SceneTransition");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SceneTransition>();
    }

    private bool busy;
    private float alpha;
    private string errorMessage = "";
    private float errorUntil;
    private GUIStyle style;

    private IEnumerator Run(string sceneName, float fadeOut, float fadeIn)
    {
        busy = true;

        yield return Fade(0f, 1f, fadeOut);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        while (op != null && !op.isDone) yield return null;
        yield return null;      // satu frame agar Start() di scene baru sempat berjalan

        yield return Fade(1f, 0f, fadeIn);
        busy = false;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (duration <= 0.01f)
        {
            alpha = to;
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }
        alpha = to;
    }

    private void ShowError(string msg)
    {
        errorMessage = msg;
        errorUntil = Time.unscaledTime + 6f;
    }

    private void OnGUI()
    {
        GUI.depth = -1000;     // di depan HUD lain

        if (alpha > 0.001f)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        if (Time.unscaledTime < errorUntil)
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.fontSize = 18;
                style.wordWrap = true;
                style.alignment = TextAnchor.MiddleCenter;
                style.normal.textColor = Color.white;
            }

            Color prev = GUI.color;
            GUI.color = new Color(0.6f, 0f, 0f, 0.9f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, 64f), Texture2D.whiteTexture);
            GUI.color = prev;
            GUI.Label(new Rect(10f, 0f, Screen.width - 20f, 64f), errorMessage, style);
        }
    }
}
