using UnityEngine;
using TMPro;

// Panel timer (di atas panel darah): menghitung waktu berjalan mm:ss.
public class PanelTimer : MonoBehaviour
{
    [SerializeField] TMP_Text labelTimer;   // Label_Timer
    float waktu;

    void Update()
    {
        waktu += Time.deltaTime;
        int menit = (int)(waktu / 60);
        int detik = (int)(waktu % 60);
        labelTimer.text = menit.ToString("00") + ":" + detik.ToString("00");
    }
}