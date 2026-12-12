using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// 재생하면 노을에서 밤으로 시간이 흐르게 한다.
/// 해(Directional Light)를 지평선 아래로 내리면서 해 색, 하늘(Procedural Skybox), 안개, 주변광을 함께 바꾸고,
/// 밤이 되면 달빛과 불빛(Point/Spot Light)을 서서히 켠다.
/// R 키: 노을부터 다시 시작, N 키: 바로 밤으로, C 키: 고정 카메라와 걷는 시점 바꾸기, P 키: 곡선 경로 카메라 켜고 끄기.
/// </summary>
public class DayNightCycle : MonoBehaviour
{
    [Header("시간")]
    [Tooltip("시작하고 노을을 그대로 보여주는 시간(초)")]
    public float sunsetHold = 8f;
    [Tooltip("노을에서 밤까지 걸리는 시간(초)")]
    public float duration = 40f;

    [Header("해와 달")]
    [Tooltip("비워 두면 재생할 때 해(Directional Light)를 새로 만듦")]
    public Light sunLight;
    [Tooltip("비워 두면 장면의 Sun(지금의 푸른 Directional Light)을 달빛으로 씀")]
    public Light moonLight;
    [Tooltip("해가 지는 방향 (Y 회전). ShotCamera가 보는 쪽 하늘에 해가 보이게 맞춤")]
    public float sunYaw = 200f;
    [Tooltip("시작할 때 해의 높이 (도). 작을수록 낮게 깔린 노을")]
    public float sunStartPitch = 8f;
    [Tooltip("끝날 때 해의 높이 (도). 음수면 지평선 아래")]
    public float sunEndPitch = -12f;
    public Gradient sunColor;
    public AnimationCurve sunIntensity = new AnimationCurve(
        new Keyframe(0f, 1.6f), new Keyframe(0.3f, 1.1f), new Keyframe(0.45f, 0f), new Keyframe(1f, 0f));

    [Header("하늘, 안개, 주변광 (왼쪽 노을 → 오른쪽 밤)")]
    public Gradient skyTint;
    public Gradient fogColor;
    public Gradient ambientColor;
    public float sunsetSkyExposure = 1.3f, nightSkyExposure = 0.8f;
    public float sunsetAtmosphere = 1.4f, nightAtmosphere = 0.5f;
    public float sunsetFogDensity = 0.015f, nightFogDensity = 0.03f;

    [Header("밤에 켜지는 불빛")]
    [Tooltip("켜 두면 장면의 Point/Spot Light를 모두 찾아 밤이 될수록 켬")]
    public bool collectNightLights = true;
    public List<Light> nightLights = new List<Light>();
    [Tooltip("이 진행도(0~1)부터 밤이 시작됨")]
    [Range(0f, 1f)] public float nightStart = 0.55f;
    [Tooltip("밤이 절반 넘게 되면 켜지는 오브젝트 (예: 별)")]
    public List<GameObject> nightObjects = new List<GameObject>();

    [Header("카메라")]
    [Tooltip("시작할 때 보여줄 고정 카메라. C 키로 걷는 시점과 바꿈")]
    public GameObject shotCamera;
    [Tooltip("곡선 경로를 따라가는 카메라. P 키로 켜면 노을부터 다시 시작하며 경로를 따라감")]
    public GameObject pathCamera;

    [Header("포스트프로세싱")]
    [Tooltip("노을 전용 Volume. 밤이 될수록 Weight가 1에서 0으로 줄어듦")]
    public Volume sunsetVolume;

    private float timer;
    private float moonBase;
    private float[] nightBase;
    private Material sky;
    private float lastGIUpdate = -1f;

    // 끝나고 원래대로 되돌리기 위한 값
    private Material origSky;
    private Light origSun;
    private Color origFog, origAmbSky, origAmbEq, origAmbGround;
    private float origFogDensity;


    // 기본 색 (Inspector에서 바꾸지 않았으면 이 값을 씀)
    private void SetDefaultsIfUnset()
    {
        if (IsUnset(sunColor)) sunColor = MakeGradient(
            new Color(1.00f, 0.62f, 0.30f), new Color(1.00f, 0.42f, 0.18f), new Color(0.85f, 0.25f, 0.15f), new Color(0.50f, 0.20f, 0.25f));
        if (IsUnset(skyTint)) skyTint = MakeGradient(
            new Color(0.95f, 0.55f, 0.35f), new Color(0.80f, 0.40f, 0.35f), new Color(0.35f, 0.22f, 0.35f), new Color(0.098f, 0.137f, 0.314f));
        if (IsUnset(fogColor)) fogColor = MakeGradient(
            new Color(0.85f, 0.50f, 0.25f), new Color(0.65f, 0.32f, 0.20f), new Color(0.25f, 0.15f, 0.20f), new Color(0.059f, 0.078f, 0.157f));
        if (IsUnset(ambientColor)) ambientColor = MakeGradient(
            new Color(0.60f, 0.40f, 0.28f), new Color(0.45f, 0.28f, 0.25f), new Color(0.22f, 0.18f, 0.28f), new Color(0.118f, 0.176f, 0.353f));
    }

    // 비어 있거나 Unity 기본값(흰색 두 칸)인 Gradient인지
    private static bool IsUnset(Gradient g)
    {
        if (g == null) return true;
        var k = g.colorKeys;
        if (k.Length != 2) return false;
        return k[0].color == Color.white && k[1].color == Color.white;
    }

    private void Reset() { SetDefaultsIfUnset(); }
    private void OnValidate() { SetDefaultsIfUnset(); }

    private static Gradient MakeGradient(params Color[] colors)
    {
        var g = new Gradient();
        var ck = new GradientColorKey[colors.Length];
        for (int i = 0; i < colors.Length; i++)
            ck[i] = new GradientColorKey(colors[i], colors.Length == 1 ? 0f : (float)i / (colors.Length - 1));
        g.SetKeys(ck, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }

    private void Start()
    {
        SetDefaultsIfUnset();
        origSky = RenderSettings.skybox;
        origSun = RenderSettings.sun;
        origFog = RenderSettings.fogColor;
        origFogDensity = RenderSettings.fogDensity;
        origAmbSky = RenderSettings.ambientSkyColor;
        origAmbEq = RenderSettings.ambientEquatorColor;
        origAmbGround = RenderSettings.ambientGroundColor;

        if (moonLight == null) moonLight = RenderSettings.sun;
        moonBase = moonLight != null ? moonLight.intensity : 0f;

        if (sunLight == null)
        {
            var go = new GameObject("Sun (DayNightCycle)");
            sunLight = go.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.shadows = LightShadows.Soft;
        }
        RenderSettings.sun = sunLight;

        // 하늘 머티리얼은 복사본만 바꿈 (원본 에셋은 그대로)
        if (origSky != null)
        {
            sky = new Material(origSky);
            RenderSettings.skybox = sky;
        }

        if (collectNightLights)
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if ((l.type == LightType.Point || l.type == LightType.Spot) && !nightLights.Contains(l))
                    nightLights.Add(l);
        }
        nightBase = new float[nightLights.Count];
        for (int i = 0; i < nightLights.Count; i++)
            nightBase[i] = nightLights[i] != null ? nightLights[i].intensity : 0f;

        timer = 0f;
        Apply(0f);
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.rKey.wasPressedThisFrame) timer = 0f;
            if (kb.nKey.wasPressedThisFrame) timer = sunsetHold + duration;
            if (kb.cKey.wasPressedThisFrame && shotCamera != null) shotCamera.SetActive(!shotCamera.activeSelf);
            if (kb.pKey.wasPressedThisFrame && pathCamera != null)
            {
                bool on = !pathCamera.activeSelf;
                pathCamera.SetActive(on);
                if (on) timer = 0f;   // 경로가 시작되면 노을부터 다시
            }
        }

        timer += Time.deltaTime;
        float u = Mathf.Clamp01((timer - sunsetHold) / Mathf.Max(0.01f, duration));
        Apply(u);
    }

    // u: 0이면 노을, 1이면 밤
    private void Apply(float u)
    {
        float night = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(nightStart, 1f, u));

        // 해: 정해진 방향에서 지평선 아래로 내려감
        float pitch = Mathf.Lerp(sunStartPitch, sunEndPitch, u);
        sunLight.transform.rotation = Quaternion.Euler(pitch, sunYaw, 0f);
        sunLight.color = sunColor.Evaluate(u);
        sunLight.intensity = sunIntensity.Evaluate(u);
        sunLight.enabled = sunLight.intensity > 0.001f;

        // 달빛과 불빛은 밤이 될수록 켜짐
        if (moonLight != null) moonLight.intensity = moonBase * night;
        for (int i = 0; i < nightLights.Count; i++)
            if (nightLights[i] != null) nightLights[i].intensity = nightBase[i] * night;

        // 하늘
        if (sky != null)
        {
            if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", skyTint.Evaluate(u));
            if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", Mathf.Lerp(sunsetSkyExposure, nightSkyExposure, u));
            if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", Mathf.Lerp(sunsetAtmosphere, nightAtmosphere, u));
        }

        // 안개와 주변광 (Trilight: 하늘, 지평선, 땅)
        RenderSettings.fogColor = fogColor.Evaluate(u);
        RenderSettings.fogDensity = Mathf.Lerp(sunsetFogDensity, nightFogDensity, u);
        Color amb = ambientColor.Evaluate(u);
        RenderSettings.ambientSkyColor = amb;
        RenderSettings.ambientEquatorColor = amb * 0.7f;
        RenderSettings.ambientGroundColor = amb * 0.4f;

        // 연꽃등 셰이더(Final_LotusLantern)가 밤에만 밝게 빛나도록 전역 값을 넘김 (노을 1 → 밤 0)
        Shader.SetGlobalFloat("_FinalDayAmount", 1f - night);

        // 노을 Volume은 밤이 될수록 약해짐
        if (sunsetVolume != null) sunsetVolume.weight = 1f - night;

        // 별 같은 밤 오브젝트는 밤이 절반을 넘으면 켬
        foreach (var go in nightObjects)
            if (go != null && go.activeSelf != (night > 0.5f)) go.SetActive(night > 0.5f);

        // 주변광(SH)을 새 색으로 다시 계산 (셰이더의 SampleSH가 이 값을 씀)
        if (Time.unscaledTime - lastGIUpdate > 0.2f)
        {
            DynamicGI.UpdateEnvironment();
            lastGIUpdate = Time.unscaledTime;
        }
    }

    private void OnDisable()
    {
        if (origSky == null && origSun == null) return;
        RenderSettings.skybox = origSky;
        RenderSettings.sun = origSun;
        RenderSettings.fogColor = origFog;
        RenderSettings.fogDensity = origFogDensity;
        RenderSettings.ambientSkyColor = origAmbSky;
        RenderSettings.ambientEquatorColor = origAmbEq;
        RenderSettings.ambientGroundColor = origAmbGround;
        if (moonLight != null) moonLight.intensity = moonBase;
        for (int i = 0; nightBase != null && i < nightLights.Count; i++)
            if (nightLights[i] != null) nightLights[i].intensity = nightBase[i];
        if (sunsetVolume != null) sunsetVolume.weight = 1f;
        Shader.SetGlobalFloat("_FinalDayAmount", 0f);
        foreach (var go in nightObjects)
            if (go != null) go.SetActive(true);
    }
}
