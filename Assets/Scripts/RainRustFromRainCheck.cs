using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class RainRustFromRainCheck : MonoBehaviour
{
    [Header("References")]
    public RainCheck rainCheck;
    public Volume volume;

    [Header("Rust")]
    [Range(0f, 1f)]
    public float rainExposure;

    public float increaseSpeed = 0.15f;

    [Header("Heal → Clean")]
    public float rustCleanPerHeal = 0.01f; // quantité de rouille retirée par point de vie

    ColorAdjustments color;
    Vignette vignette;
    FilmGrain grain;

    void Start()
    {
        if (rainCheck == null)
            rainCheck = FindObjectOfType<RainCheck>();

        rainCheck.OnHealed += OnPlayerHealed;

        volume.profile.TryGet(out color);
        volume.profile.TryGet(out vignette);
        volume.profile.TryGet(out grain);
    }

    void OnDestroy()
    {
        if (rainCheck != null)
            rainCheck.OnHealed -= OnPlayerHealed;
    }

    void Update()
    {
        // 🌧️ Accumulation uniquement sous la pluie
        if (rainCheck != null && rainCheck.IsRaining())
        {
            rainExposure += Time.deltaTime * increaseSpeed;
            rainExposure = Mathf.Clamp01(rainExposure);
        }

        UpdateVisuals();
    }

    void OnPlayerHealed(float healAmount)
    {
        // ❤️ Le heal nettoie la rouille
        rainExposure -= healAmount * rustCleanPerHeal;
        rainExposure = Mathf.Clamp01(rainExposure);
    }

    void UpdateVisuals()
    {
        color.colorFilter.value = Color.Lerp(
            Color.white,
            new Color(0.6f, 0.35f, 0.2f),
            rainExposure
        );

        vignette.intensity.value = Mathf.Lerp(0.1f, 0.45f, rainExposure);
        grain.intensity.value = Mathf.Lerp(0f, 0.5f, rainExposure);
    }
}
