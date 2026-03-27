using UnityEngine;
using UnityEngine.UI;
using Player; // Namespace de ton PhysicsFPController

public class DashUI : MonoBehaviour
{
    public PhysicsFPController playerController; // Le player
    public Image dashImage; // Image UI avec Fill

    [Header("Colors")]
    public Color dashReadyColor = Color.green;
    public Color dashUnavailableColor = Color.gray;

    [Header("Flash Settings")]
    public float flashSpeed = 5f; // vitesse du flash

    private float targetFill = 1f;

    void Update()
    {
        if (playerController == null || dashImage == null) return;

        if (playerController.CanDash())
        {
            dashImage.color = Color.Lerp(dashImage.color, dashReadyColor, Time.deltaTime * flashSpeed);
            targetFill = 1f;
        }
        else
        {
            dashImage.color = Color.Lerp(dashImage.color, dashUnavailableColor, Time.deltaTime * flashSpeed);
            targetFill = 0f;
        }

        // Remplissage progressif
        dashImage.fillAmount = Mathf.Lerp(dashImage.fillAmount, targetFill, Time.deltaTime * flashSpeed);
    }
}
