using UnityEngine;

// Satu acuan waktu untuk durasi berjalan dan sisa interval.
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
