using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Warna Utama Kelompok 1 (#00A99D)")]
    public Color primaryTosca = new Color(0f, 0.663f, 0.616f); // Hex #00A99D

    [Header("Elemen UI Adaptif")]
    public GameObject breathingGuidePanel; // Panduan pernapasan saat Panik
    public Light evacuationPathLight;     // Lampu marka evakuasi saat Ragu-Ragu
    public Image breathingCircleImage;

    [Header("Jalan Lain / Fallback")]
    public KeyCode fallbackKey = KeyCode.E;

    void Start()
    {
        if (breathingCircleImage != null)
            breathingCircleImage.color = primaryTosca;
    }

    void Update()
    {
        if (Input.GetKeyDown(fallbackKey))
        {
            Debug.Log("Jalan Lain (Fallback) diaktifkan via keyboard.");
        }
    }

    // Dipanggil dari skrip UDP Receiver ketika model Random Forest mengirimkan klasifikasi
    public void OnPlayerStateUpdated(string playerState, float confidence)
    {
        switch (playerState)
        {
            case "Panik":
                if (breathingGuidePanel != null) breathingGuidePanel.SetActive(true);
                if (evacuationPathLight != null) evacuationPathLight.intensity = 1.5f;
                break;

            case "Ragu-Ragu":
                if (breathingGuidePanel != null) breathingGuidePanel.SetActive(false);
                if (evacuationPathLight != null) evacuationPathLight.intensity = 5.0f; // Marka toska diperkuat
                break;

            case "Tenang":
                if (breathingGuidePanel != null) breathingGuidePanel.SetActive(false);
                if (evacuationPathLight != null) evacuationPathLight.intensity = 0.3f; // Redup bertahap
                break;
        }
    }
}