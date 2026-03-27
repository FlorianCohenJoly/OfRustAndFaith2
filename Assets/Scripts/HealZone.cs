using UnityEngine;

[RequireComponent(typeof(Collider))]
public class HealZone : MonoBehaviour
{
    [Header("Heal")]
    public float healPerSecond = 10f;
 
    public string acceptedTag = "Player";

    [Header("Dash refill")]

    public bool refillDashOnEnter = true;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }


    void OnTriggerEnter(Collider other)
    {

        GameObject playerRoot = other.transform.root.gameObject;

    
        if (!string.IsNullOrEmpty(acceptedTag) && !playerRoot.CompareTag(acceptedTag))
        {
            return;
        }

        if (!refillDashOnEnter) return;


        var controller = other.GetComponentInParent<Player.PhysicsFPController>();
        if (controller != null)
        {
            controller.RefillDash();
        }
    }

    void OnTriggerStay(Collider other)
    {
        GameObject playerRoot = other.transform.root.gameObject;

        // Vérif tag sur le parent racine (si défini)
        if (!string.IsNullOrEmpty(acceptedTag) && !playerRoot.CompareTag(acceptedTag))
            return;

        // Soit interface IHealable sur le parent racine
        var healable = playerRoot.GetComponent<IHealable>();
        if (healable != null)
        {
            healable.Heal(healPerSecond * Time.deltaTime);
            return;
        }

        // Soit ton script RainCheck sur le parent racine
        var rainCheck = playerRoot.GetComponent<RainCheck>();
        if (rainCheck != null)
        {
            rainCheck.Heal(healPerSecond * Time.deltaTime);
            return;
        }
    }
}
