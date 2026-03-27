using System.Collections;
using Player;
using StarterAssets;
using UnityEngine;

public class EdgeHandler : MonoBehaviour
{
    [Header("EdgeDetection")]
    public float forwardGazeDistance = 1.1f;
    private float downGazeDistance;

    [Header("Wall climb")]
    public float wallClimbDuration = 1f;
    public float wallClimbForceMin = 5f;
    public float wallClimbForceMax = 25f;
    public float wallClimbForwardDistance = 0.8f;
    public float wallClimbMaxSlopeFromVertical = 35f;
    private float _wallClimbTimer;

    [Header("Pull-up")]
    public float minForce = 10f;
    public float maxForce = 75f;
    public float timeToMaxForce = 0.5f;
    private bool pullingUp;

    [Header("Player & Camera")]
    public GameObject player;
    public Camera playerCamera;

    private PhysicsFPController _playerController;
    private Rigidbody _rb;

    private void Awake()
    {
        _playerController = player.GetComponent<PhysicsFPController>();
        _rb = player.GetComponent<Rigidbody>();
    }

    private void Start()
    {
        downGazeDistance = GetCameraHeight();
    }

    private void FixedUpdate()
    {
        DetectGaze();
    }

    private float GetCameraHeight()
    {
        return Physics.Raycast(playerCamera.transform.position, Vector3.down, out RaycastHit hit, Mathf.Infinity) ? hit.distance : 0f;
    }

    private void DetectGaze()
    {
        downGazeDistance = GetCameraHeight();
        Vector3 origin = playerCamera.transform.position + player.transform.forward * forwardGazeDistance;
        if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, downGazeDistance)) return;

        float distanceDown = hit.distance;
    }
    
    

#if UNITY_EDITOR
    [SerializeField] private bool drawDebugRays = true;
    [SerializeField] private float debugDownRayLength = 10f;

    private void OnDrawGizmos()
    {
        if (!drawDebugRays || playerCamera == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(playerCamera.transform.position, Vector3.down * debugDownRayLength);
        Gizmos.color = Color.magenta;
        Gizmos.DrawRay(playerCamera.transform.position, player.transform.forward * forwardGazeDistance);
        Gizmos.DrawRay(playerCamera.transform.position + player.transform.forward * forwardGazeDistance, Vector3.down * debugDownRayLength);
        Vector3 fwd = player != null ? player.transform.forward : Vector3.forward;
        fwd.y = 0f;
        fwd.Normalize();
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(playerCamera.transform.position, fwd * wallClimbForwardDistance);
    }
#endif
}
