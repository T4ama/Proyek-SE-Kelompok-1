using UnityEngine;

public sealed class RunData : IRunReadings
{
    readonly WaktuPermainan clock;
    public float Nyawa { get; private set; }
    public float NyawaMaks { get; }
    public float SisaWaktu => clock.SisaWaktu;
    public bool TerkenaPanas { get; private set; }
    public bool Mati { get; private set; }
    public bool Selesai { get; private set; }

    public RunData(WaktuPermainan clock, float capacity)
    {
        this.clock = clock;
        NyawaMaks = capacity;
        Reset();
    }

    public void Reset()
    {
        Nyawa = NyawaMaks;
        Mati = Selesai = TerkenaPanas = false;
        clock.Ulang();
    }

    public void Apply(bool direct, float density, float threshold, float directRate, float ambientRate, float dt)
    {
        if (Mati || Selesai) return;
        TerkenaPanas = direct;
        float rate = (direct ? directRate : 0f) + (density > threshold ? density * ambientRate : 0f);
        Nyawa = Mathf.Max(0f, Nyawa - Mathf.Max(0f, rate) * dt);
    }

    public void Finish(bool success)
    {
        if (Mati || Selesai) return;
        clock.Hentikan();
        TerkenaPanas = false;
        Selesai = success;
        Mati = !success;
    }
}
