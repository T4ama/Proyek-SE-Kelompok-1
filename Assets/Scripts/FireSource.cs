// Satu sumber api. Prefab P_Fire berisi komponen ini beserta lima lapisan
// ParticleSystem (inti api, api luar, bara, asap, cahaya lantai) dan satu Light.
//
// Animasi:
//   - api membesar bertahap dari kecil ke penuh selama growTime detik (kurva growth)
//   - tiap frame, laju emisi, ukuran, dan kecepatan partikel diskalakan mengikuti intensitas
//   - cahaya berkedip memakai Perlin noise
//   - asap naik, lalu menumpuk di bawah plafon (bidang tumbukan CeilingPlane) dan menyebar
//
// Dari skrip lain (mis. HazardDirector):
//   fire.Ignite();  fire.Extinguish(3f);
//   FireSource.HeatAt(posisiPemain)   -> true bila berada di zona panas (bahaya langsung)
//   FireSource.SmokeAt(posisiPemain)  -> 0..1 kepekatan asap di titik itu
//   FireSource.OnAnyIgnited           -> event saat api mana pun mulai menyala (sirine memakainya)

using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class FireSource : MonoBehaviour
{
    // ---------------------------------------------------------------
    //  Daftar global
    // ---------------------------------------------------------------
    public static event Action<FireSource> OnAnyIgnited;

    private static readonly List<FireSource> burning = new List<FireSource>();

    public static bool AnyBurning { get { return burning.Count > 0; } }

    public static bool HeatAt(Vector3 worldPos)
    {
        for (int i = 0; i < burning.Count; i++)
        {
            if (burning[i].IsInHeat(worldPos)) return true;
        }
        return false;
    }

    public static float SmokeAt(Vector3 worldPos)
    {
        float best = 0f;
        for (int i = 0; i < burning.Count; i++)
            best = Mathf.Max(best, burning[i].SmokeDensityAt(worldPos));
        return best;
    }

    // ---------------------------------------------------------------
    //  Pengaturan
    // ---------------------------------------------------------------
    [Header("Waktu")]
    public bool igniteOnStart = true;
    public float startDelay = 0f;
    [Tooltip("Detik sampai api mencapai ukuran penuh.")]
    public float growTime = 120f;
    public AnimationCurve growth = AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1f);

    [Header("Ukuran")]
    public float minScale = 0.35f;
    public float maxScale = 1.4f;
    public float minHeatRadius = 0.7f;
    public float maxHeatRadius = 3.5f;
    public float maxSmokeRadius = 14f;
    [Tooltip("Tinggi plafon dari posisi api. Asap berhenti naik di ketinggian ini.")]
    public float ceilingHeight = 3f;

    [Header("Cahaya")]
    public float lightIntensity = 3f;
    public float lightRange = 7f;
    public float flickerSpeed = 8f;

    [Header("Referensi")]
    public ParticleSystem flameCore;
    public ParticleSystem flameOuter;
    public ParticleSystem embers;
    public ParticleSystem smoke;
    public ParticleSystem glow;
    public Light fireLight;
    public Transform ceilingPlane;

    [Header("Status (hanya baca)")]
    [Range(0f, 1f)] public float intensity;

    public bool IsBurning { get; private set; }
    public float HeatRadius { get { return Mathf.Lerp(minHeatRadius, maxHeatRadius, intensity); } }
    public float SmokeRadius { get { return Mathf.Lerp(2f, maxSmokeRadius, intensity); } }

    // ---------------------------------------------------------------
    //  Internal
    // ---------------------------------------------------------------
    private enum Kind { Flame, Ember, Glow, Smoke }

    private class Layer
    {
        public ParticleSystem ps;
        public Kind kind;
        public ParticleSystem.MinMaxCurve rate, size, speed;   // nilai dasar dari prefab
    }

    private readonly List<Layer> layers = new List<Layer>();
    private bool pending;
    private float igniteAt;
    private float burnStart;
    private float lightSeed;
    private bool extinguishing;
    private float extinguishT;
    private float extinguishDuration = 3f;

    private void Awake()
    {
        AddLayer(flameCore, Kind.Flame);
        AddLayer(flameOuter, Kind.Flame);
        AddLayer(glow, Kind.Glow);
        AddLayer(embers, Kind.Ember);
        AddLayer(smoke, Kind.Smoke);

        if (ceilingPlane != null)
        {
            // Normal bidang menghadap ke bawah, sehingga partikel asap yang naik berhenti di plafon.
            ceilingPlane.localPosition = new Vector3(0f, ceilingHeight, 0f);
            ceilingPlane.localRotation = Quaternion.Euler(180f, 0f, 0f);
        }

        lightSeed = UnityEngine.Random.value * 100f;
        SetEmitting(false);
        if (fireLight != null) fireLight.enabled = false;
    }

    private void Start()
    {
        if (igniteOnStart) Ignite();
    }

    private void OnDisable()
    {
        burning.Remove(this);
    }

    private void OnEnable()
    {
        if (IsBurning && !burning.Contains(this)) burning.Add(this);
    }

    private void Update()
    {
        if (pending && Time.time >= igniteAt)
        {
            pending = false;
            BeginBurn();
        }

        if (!IsBurning) return;

        float u = growTime > 0.01f ? Mathf.Clamp01((Time.time - burnStart) / growTime) : 1f;
        float value = growth.Evaluate(u);

        if (extinguishing)
        {
            extinguishT += Time.deltaTime / Mathf.Max(0.05f, extinguishDuration);
            value *= 1f - Mathf.Clamp01(extinguishT);
            if (extinguishT >= 1f)
            {
                EndBurn();
                return;
            }
        }

        intensity = Mathf.Clamp01(value);
        ApplyIntensity();
    }

    // ---------------------------------------------------------------
    //  API publik
    // ---------------------------------------------------------------
    [ContextMenu("Nyalakan")]
    public void Ignite()
    {
        if (IsBurning || pending) return;
        pending = true;
        igniteAt = Time.time + Mathf.Max(0f, startDelay);
    }

    [ContextMenu("Padamkan")]
    public void Extinguish()
    {
        Extinguish(3f);
    }

    public void Extinguish(float duration)
    {
        pending = false;
        if (!IsBurning) return;
        extinguishing = true;
        extinguishT = 0f;
        extinguishDuration = duration;
    }

    public bool IsInHeat(Vector3 p)
    {
        if (!IsBurning) return false;
        return FlatDistance(p) <= HeatRadius && Mathf.Abs(p.y - transform.position.y) < ceilingHeight;
    }

    public float SmokeDensityAt(Vector3 p)
    {
        if (!IsBurning) return 0f;
        return Mathf.Clamp01(1f - FlatDistance(p) / SmokeRadius) * Mathf.Lerp(0.3f, 1f, intensity);
    }

    // ---------------------------------------------------------------
    //  Implementasi
    // ---------------------------------------------------------------
    private void BeginBurn()
    {
        IsBurning = true;
        extinguishing = false;
        burnStart = Time.time;
        if (!burning.Contains(this)) burning.Add(this);

        SetEmitting(true);
        if (fireLight != null) fireLight.enabled = true;

        intensity = Mathf.Clamp01(growth.Evaluate(0f));
        ApplyIntensity();

        Action<FireSource> handler = OnAnyIgnited;
        if (handler != null) handler(this);
    }

    private void EndBurn()
    {
        IsBurning = false;
        extinguishing = false;
        intensity = 0f;
        burning.Remove(this);

        for (int i = 0; i < layers.Count; i++)
            layers[i].ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);   // asap yang tersisa menghilang sendiri
        if (fireLight != null) fireLight.enabled = false;
    }

    private void AddLayer(ParticleSystem ps, Kind kind)
    {
        if (ps == null) return;
        var main = ps.main;
        var em = ps.emission;
        layers.Add(new Layer
        {
            ps = ps,
            kind = kind,
            rate = em.rateOverTime,
            size = main.startSize,
            speed = main.startSpeed
        });
    }

    private void SetEmitting(bool on)
    {
        for (int i = 0; i < layers.Count; i++)
        {
            if (on) layers[i].ps.Play(true);
            else layers[i].ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void ApplyIntensity()
    {
        float k = Mathf.Lerp(minScale, maxScale, intensity);

        for (int i = 0; i < layers.Count; i++)
        {
            Layer l = layers[i];
            float rateMul, sizeMul, speedMul;
            switch (l.kind)
            {
                case Kind.Flame:
                    rateMul = Mathf.Lerp(0.35f, 1f, intensity);
                    sizeMul = k;
                    speedMul = Mathf.Lerp(0.6f, 1.15f, intensity);
                    break;
                case Kind.Ember:
                    rateMul = intensity * intensity;
                    sizeMul = 1f;
                    speedMul = Mathf.Lerp(0.7f, 1.2f, intensity);
                    break;
                case Kind.Glow:
                    rateMul = 1f;
                    sizeMul = k;
                    speedMul = 1f;
                    break;
                default:    // asap
                    rateMul = Mathf.Lerp(0.25f, 1.4f, intensity);
                    sizeMul = Mathf.Lerp(0.7f, 1.3f, intensity);
                    speedMul = 1f;
                    break;
            }

            var main = l.ps.main;
            var em = l.ps.emission;
            em.rateOverTime = Scale(l.rate, rateMul);
            main.startSize = Scale(l.size, sizeMul);
            main.startSpeed = Scale(l.speed, speedMul);
        }

        if (fireLight != null)
        {
            float n = Mathf.PerlinNoise(Time.time * flickerSpeed, lightSeed);
            float n2 = Mathf.PerlinNoise(lightSeed, Time.time * flickerSpeed * 0.7f);
            fireLight.intensity = lightIntensity * intensity * Mathf.Lerp(0.55f, 1.25f, n);
            fireLight.range = lightRange * Mathf.Lerp(0.5f, 1.1f, intensity);
            fireLight.color = Color.Lerp(new Color(1f, 0.38f, 0.1f), new Color(1f, 0.7f, 0.25f), n2);
        }
    }

    private static ParticleSystem.MinMaxCurve Scale(ParticleSystem.MinMaxCurve c, float f)
    {
        switch (c.mode)
        {
            case ParticleSystemCurveMode.Constant:
                c.constant *= f;
                break;
            case ParticleSystemCurveMode.TwoConstants:
                c.constantMin *= f;
                c.constantMax *= f;
                break;
            default:
                c.curveMultiplier *= f;
                break;
        }
        return c;
    }

    private float FlatDistance(Vector3 p)
    {
        Vector3 o = transform.position;
        float dx = p.x - o.x;
        float dz = p.z - o.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, maxHeatRadius);
        Gizmos.color = new Color(0.6f, 0.6f, 0.6f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, maxSmokeRadius);
    }
}
