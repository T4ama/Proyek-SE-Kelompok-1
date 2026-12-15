using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PanelStatus : MonoBehaviour
{
    [Header("HP")]
    [SerializeField] Image isiBar;      // Bar_Fill
    [SerializeField] TMP_Text teksHP;   // Teks_HP
    [SerializeField] Color warnaAman = new Color(0.18f, 0.80f, 0.44f);
    [SerializeField] Color warnaWaspada = new Color(0.95f, 0.77f, 0.06f);
    [SerializeField] Color warnaBahaya = new Color(0.91f, 0.30f, 0.24f);

    [Header("Waktu")]
    [SerializeField] TMP_Text teksWaktu;
    [SerializeField] float batasMerah = 30f;
    [SerializeField] Color warnaWaktuNormal = Color.white;
    [SerializeField] Color warnaWaktuMerah = new Color(0.91f, 0.30f, 0.24f);

    public void SetHP(float sekarang, float maks)
    {
        float rasio = maks > 0f ? Mathf.Clamp01(sekarang / maks) : 0f;
        isiBar.fillAmount = rasio;
        teksHP.text = $"Health: {Mathf.CeilToInt(sekarang)}";
        isiBar.color = rasio > 0.5f
            ? Color.Lerp(warnaWaspada, warnaAman, (rasio - 0.5f) / 0.5f)
            : Color.Lerp(warnaBahaya, warnaWaspada, rasio / 0.5f);
    }

    public void SetWaktu(float detik)
    {
        detik = Mathf.Max(0f, detik);
        int m = Mathf.FloorToInt(detik / 60f);
        int s = Mathf.FloorToInt(detik % 60f);
        teksWaktu.text = $"TIME {m:00}:{s:00}";
        teksWaktu.color = detik <= batasMerah ? warnaWaktuMerah : warnaWaktuNormal;
    }
}