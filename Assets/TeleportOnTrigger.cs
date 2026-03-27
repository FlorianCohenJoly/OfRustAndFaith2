using UnityEngine;

public class TeleportOnTrigger : MonoBehaviour
{
    public Transform destination; // Position où téléporter le joueur
    public GameObject player;
    public void Start()
    {
        if (!player)
            player = GameObject.FindGameObjectWithTag("Player");
    }
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("=== TRIGGER ENTER ===");
        Debug.Log("Objet détecté : " + other.name);
        Debug.Log("Tag de l'objet : " + other.tag);

        if (other.CompareTag("Player"))
        {
            Debug.Log("✔️ Player détecté");
            player.transform.position = destination.transform.position;

        }
        else
        {
            Debug.Log("❌ Objet ignoré (pas Player)");
        }
    }
}