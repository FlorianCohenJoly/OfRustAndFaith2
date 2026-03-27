using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    private GameObject playerPrefabSpawn;

    private GameObject player;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playerPrefabSpawn = GameObject.FindWithTag("PlayerPrefab");
        player = GameObject.FindWithTag("Player");
    }

    // Update is called once per frame
    void Update()
    {
        #if UNITY_STANDALONE || UNITY_EDITOR
        if (Input.GetKey(KeyCode.R))
        {
            player.transform.position = playerPrefabSpawn.transform.position;
        }
        #endif
    }
}
