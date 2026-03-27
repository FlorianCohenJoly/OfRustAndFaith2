using UnityEngine;

public class Respawn : MonoBehaviour
{
    [Header("Respawn Point")]
    public GameObject RespawnPoint;
    private GameObject PlayerPrefabSpawn;
    private GameObject Player;

    private void Awake()
    {
        PlayerPrefabSpawn = GameObject.FindGameObjectWithTag("PlayerPrefab");
        Player = GameObject.FindGameObjectWithTag("Player");
    }

    private void OnTriggerEnter(Collider other)
    {
        // if(PlayerPrefabSpawn.transform.position == RespawnPoint.transform.position) return;
        // if (!other.CompareTag("Player")) return; // I think it's playuerPrefab and not player that hits ? 
        print(other.gameObject.name);
        // Needed to "sync" player and it's spawn prefab
        Vector3 savedPosition = Player.transform.position;
        Quaternion savedRotation = Player.transform.rotation;

        PlayerPrefabSpawn.transform.position = RespawnPoint.transform.position;

        Player.transform.position = savedPosition;
        Player.transform.rotation = savedRotation;
    }
}
