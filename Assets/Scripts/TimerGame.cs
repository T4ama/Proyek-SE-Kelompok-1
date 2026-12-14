
using UnityEngine;
using TMPro;

public class TimerGame : MonoBehaviour
{
    public TMP_Text labelTimer;

    private float waktu = 0f;

    void Update()
    {
        waktu += Time.deltaTime;

        int menit = Mathf.FloorToInt(waktu / 60);
        int detik = Mathf.FloorToInt(waktu % 60);

        labelTimer.text = "TIME " +
            menit.ToString("00") + ":" +
            detik.ToString("00");
    }
}
