using UnityEngine;
using UnityEngine.Rendering;

// Mengubah langit, matahari/bulan, ambient, dan fog sesuai jam di DayManager.
// Pasang di objek kosong (misalnya "DayNight") lalu isi field Sun.
public class DayNightController : MonoBehaviour
{
    [Header("Referensi")]
    public Light sun;                       // Directional Light utama
    public float sunYaw = 170f;             // arah matahari terbit-tenggelam

    [Header("Warna & Intensitas (0 = 00:00, 0.25 = 06:00, 0.5 = 12:00, 0.75 = 18:00, 1 = 24:00)")]
    public Gradient sunColor;
    public AnimationCurve sunIntensity;
    public Gradient ambientColor;
    public Gradient fogColor;
    public AnimationCurve skyExposure;      // kecerahan langit (skybox)

    [Header("Opsi")]
    public bool useFlatAmbient = true;
    public bool controlFog = true;

    [Header("Lampu Malam (lampu jalan, lampion, dll)")]
    public GameObject[] nightObjects;
    public float nightStartHour = 18f;
    public float nightEndHour = 6f;

    Material skyInstance;
    bool lampsInitialized, lampsOn;

    void Start()
    {
        if (sun == null) sun = RenderSettings.sun;
        if (sun == null) sun = FindDirectionalLight();

        // Pakai salinan skybox supaya asset aslinya tidak ikut berubah
        if (RenderSettings.skybox != null)
        {
            skyInstance = new Material(RenderSettings.skybox);
            RenderSettings.skybox = skyInstance;
        }

        if (useFlatAmbient) RenderSettings.ambientMode = AmbientMode.Flat;
    }

    void OnDestroy()
    {
        if (skyInstance != null) Destroy(skyInstance);
    }

    void Update()
    {
        if (DayManager.instance == null || sun == null) return;
        Apply(DayManager.instance.CurrentHour);
    }

    void Apply(float hour)
    {
        float t = Mathf.Repeat(hour, 24f) / 24f;

        // Matahari: 06:00 terbit, 12:00 di atas, 18:00 terbenam.
        // Malam hari "bulan" mengikuti busur yang sama (cahaya tidak dari bawah).
        float angle = Mathf.Repeat((hour - 6f) / 24f * 360f, 360f);
        if (angle > 180f) angle -= 180f;
        sun.transform.rotation = Quaternion.Euler(angle, sunYaw, 0f);

        sun.color = sunColor.Evaluate(t);
        sun.intensity = sunIntensity.Evaluate(t);

        if (useFlatAmbient) RenderSettings.ambientLight = ambientColor.Evaluate(t);
        if (controlFog) RenderSettings.fogColor = fogColor.Evaluate(t);

        if (skyInstance != null && skyInstance.HasProperty("_Exposure"))
            skyInstance.SetFloat("_Exposure", skyExposure.Evaluate(t));

        UpdateNightObjects(hour);
    }

    void UpdateNightObjects(float hour)
    {
        bool isNight = hour >= nightStartHour || hour < nightEndHour;
        if (lampsInitialized && isNight == lampsOn) return;

        lampsInitialized = true;
        lampsOn = isNight;
        foreach (var o in nightObjects)
            if (o != null) o.SetActive(isNight);
    }

    Light FindDirectionalLight()
    {
        foreach (var l in FindObjectsOfType<Light>())
            if (l.type == LightType.Directional) return l;
        return null;
    }

    // ---------- Nilai awal ----------
    void Reset()
    {
        SetDefaults();
        sun = FindDirectionalLight();
    }

    [ContextMenu("Reset Warna ke Default")]
    void SetDefaults()
    {
        sunColor = MakeGradient(
            (0.00f, new Color(0.20f, 0.25f, 0.50f)),
            (0.22f, new Color(0.25f, 0.30f, 0.55f)),
            (0.27f, new Color(1.00f, 0.60f, 0.30f)),   // matahari terbit
            (0.35f, new Color(1.00f, 0.95f, 0.85f)),
            (0.50f, new Color(1.00f, 0.96f, 0.88f)),
            (0.65f, new Color(1.00f, 0.90f, 0.75f)),
            (0.73f, new Color(1.00f, 0.50f, 0.25f)),   // matahari terbenam
            (0.80f, new Color(0.30f, 0.30f, 0.55f)),
            (1.00f, new Color(0.20f, 0.25f, 0.50f)));

        ambientColor = MakeGradient(
            (0.00f, new Color(0.08f, 0.10f, 0.22f)),
            (0.25f, new Color(0.35f, 0.30f, 0.35f)),
            (0.40f, new Color(0.60f, 0.65f, 0.70f)),
            (0.60f, new Color(0.60f, 0.65f, 0.70f)),
            (0.73f, new Color(0.45f, 0.30f, 0.30f)),
            (0.82f, new Color(0.10f, 0.12f, 0.25f)),
            (1.00f, new Color(0.08f, 0.10f, 0.22f)));

        fogColor = MakeGradient(
            (0.00f, new Color(0.05f, 0.07f, 0.15f)),
            (0.27f, new Color(0.80f, 0.55f, 0.40f)),
            (0.40f, new Color(0.70f, 0.80f, 0.90f)),
            (0.60f, new Color(0.70f, 0.80f, 0.90f)),
            (0.73f, new Color(0.80f, 0.45f, 0.30f)),
            (0.82f, new Color(0.06f, 0.08f, 0.18f)),
            (1.00f, new Color(0.05f, 0.07f, 0.15f)));

        sunIntensity = new AnimationCurve(
            new Keyframe(0.00f, 0.15f), new Keyframe(0.22f, 0.15f),
            new Keyframe(0.30f, 1.00f), new Keyframe(0.50f, 1.10f),
            new Keyframe(0.70f, 1.00f), new Keyframe(0.78f, 0.20f),
            new Keyframe(0.85f, 0.12f), new Keyframe(1.00f, 0.15f));

        skyExposure = new AnimationCurve(
            new Keyframe(0.00f, 0.12f), new Keyframe(0.22f, 0.12f),
            new Keyframe(0.30f, 1.00f), new Keyframe(0.50f, 1.20f),
            new Keyframe(0.70f, 1.00f), new Keyframe(0.78f, 0.20f),
            new Keyframe(0.85f, 0.12f), new Keyframe(1.00f, 0.12f));
    }

    static Gradient MakeGradient(params (float time, Color color)[] keys)
    {
        var colorKeys = new GradientColorKey[keys.Length];
        for (int i = 0; i < keys.Length; i++)
            colorKeys[i] = new GradientColorKey(keys[i].color, keys[i].time);

        var g = new Gradient();
        g.SetKeys(colorKeys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }
}