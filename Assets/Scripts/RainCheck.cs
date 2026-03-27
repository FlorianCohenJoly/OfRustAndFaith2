using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class RainCheck : MonoBehaviour, IHealable
{
    [Header("Raycast")]
    public Transform origin;
    public float rayDistance = 20f;
    public LayerMask obstructionMask = ~0;

    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public float damagePerSecond = 3f;

    [Header("UI")]
    public TMP_Text healthText;

    [Header("Shader")]
    public Material vignetteMaterial; // Le material de ton shader Graph
    public string vignetteProperty = "_VignetteIntensity"; // Nom exact du paramètre exposé
    public float vignetteMax = 0.95f;
    public float vignetteSpeed = 0.5f; // vitesse de montée/descente du vignette

    [Header("Debug")]
    public bool drawDebugRay = true;
    public Color debugRayColorRaining = Color.blue;
    public Color debugRayColorSheltered = Color.green;

    public event Action<float> OnHealed;

    private bool isRaining = false;
    private float targetVignette = 0f;
    private float currentVignette = 0f;

    void Reset()
    {
        origin = transform;
    }

    void Start()
    {
        if (origin == null) origin = transform;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        UpdateUI();
        UpdateVignette(0f); // initialisation
    }

    void Update()
    {
        CheckRain();

        if (isRaining)
        {
            ApplyRainDamage();
            targetVignette = vignetteMax;
        }
        

        // Animation douce du vignette
        currentVignette = Mathf.MoveTowards(currentVignette, targetVignette, vignetteSpeed * Time.deltaTime);
        UpdateVignette(currentVignette);

        UpdateUI();
    }

    void CheckRain()
    {
        Ray ray = new Ray(origin.position, Vector3.up);
        bool hit = Physics.Raycast(ray, out RaycastHit hitInfo, rayDistance, obstructionMask);
        isRaining = !hit;

        if (drawDebugRay)
        {
            Debug.DrawRay(origin.position, Vector3.up * rayDistance, isRaining ? debugRayColorRaining : debugRayColorSheltered);
            if (hit)
                Debug.DrawLine(origin.position, hitInfo.point, Color.yellow);
        }
    }

    void ApplyRainDamage()
    {
        if (currentHealth <= 0f) return;

        currentHealth -= damagePerSecond * Time.deltaTime;
        currentHealth = Mathf.Max(currentHealth, 0f);
    }

    void UpdateUI()
    {
        if (healthText != null)
            healthText.text = Mathf.CeilToInt(currentHealth).ToString();
    }

    void UpdateVignette(float value)
    {
        if (vignetteMaterial != null)
            vignetteMaterial.SetFloat(vignetteProperty, value);
    }

    public void Heal(float amount)
    {
        float before = currentHealth;
        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
        float healedAmount = currentHealth - before;

        if (healedAmount > 0f)
        {
            OnHealed?.Invoke(healedAmount);
            targetVignette = 0f; // on veut que le vignette redescende progressivement
        }

        UpdateUI();
    }

    public void Damage(float amount)
    {
        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);
        UpdateUI();
    }

    public bool IsRaining() => isRaining;
}
