using UnityEngine;

// Satu jam untuk waktu tempuh pemain dan hitung mundur HUD.
[System.Serializable]
public class WaktuPermainan
{
    [SerializeField, Min(1f)] float durasiDetik = 120f;
    float mulai;
    float? hasil;

    public float Berjalan => hasil ?? (Time.time - mulai);
    public float SisaWaktu => Mathf.Max(0f, durasiDetik - Berjalan);

    public void Ulang()
    {
        mulai = Time.time;
        hasil = null;
    }

    public void Hentikan() => hasil = Berjalan;
}
