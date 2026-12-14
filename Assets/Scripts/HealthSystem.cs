
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HealthSystem : MonoBehaviour
{
    [Header("Pengaturan Darah")]
    public float darahMaksimal = 100f;
    public float darahSekarang = 100f;

    [Header("UI Darah")]
    public Image barDarah;
    public TMP_Text labelDarah;

    void Start()
    {
        UpdateUI();
    }

    public void KurangiDarah(float damage)
    {
        darahSekarang -= damage;
        darahSekarang = Mathf.Clamp(
            darahSekarang, 0, darahMaksimal
        );

        UpdateUI();
    }

    public void TambahDarah(float heal)
    {
        darahSekarang += heal;
        darahSekarang = Mathf.Clamp(
            darahSekarang, 0, darahMaksimal
        );

        UpdateUI();
    }

    void UpdateUI()
    {
        if (barDarah != null)
        {
            barDarah.fillAmount =
                darahSekarang / darahMaksimal;
        }

        if (labelDarah != null)
        {
            labelDarah.text = "HP " +
                Mathf.RoundToInt(darahSekarang) + "/" +
                Mathf.RoundToInt(darahMaksimal);
        }
    }
}
