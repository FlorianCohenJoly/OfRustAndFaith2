using UnityEngine;

[RequireComponent(typeof(Light))]
public class FlickerLight : MonoBehaviour
{
    private Light pointLight;

    [Header("Intensity Settings")]
    public float minIntensity = 0.2f;
    public float maxIntensity = 1f;

    [Header("Flicker Speed")]
    public float minFlickerTime = 0.05f;
    public float maxFlickerTime = 0.3f;

    [Header("Chance to fully cut light")]
    [Range(0f, 1f)]
    public float chanceToTurnOff = 0.1f;

    private float timer;

    void Start()
    {
        pointLight = GetComponent<Light>();
        timer = Random.Range(minFlickerTime, maxFlickerTime);
    }

    void Update()
    {
        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            Flicker();
            timer = Random.Range(minFlickerTime, maxFlickerTime);
        }
    }

    void Flicker()
    {
        if (Random.value < chanceToTurnOff)
        {
            pointLight.intensity = 0f;
        }
        else
        {
            pointLight.intensity = Random.Range(minIntensity, maxIntensity);
        }
    }
}
