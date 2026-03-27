using Player;
using StarterAssets;
using UnityEngine;

public class LedgeGrabbing : MonoBehaviour
{
    [Header("References")]
    public PhysicsFPController playerController;
    public Transform orientation;
    public Transform camera;
    public Rigidbody rb;
    private Camera cameraComponent;

    [Header("Ledge Detection")]
    public float ledgeDetectionLength;
    public float ledgeSphereCastRadius;
    public LayerMask ledgeDetectionLayers;

    [Header("Ledge Grabbing")] 
    public float moveToLedgeSpeed;
    public float maxLedgeGrabDistance;
    public float minTimeOnLedge;
    
    [Header("Ledge Jumping")]
    public float jumpUpwardForce;
    public float jumpForwardForce;
    [Range(0f, 1f)] public float upwardLookThreshold = 0.7f; // Threshold for detecting upward look (0.7 = ~45 degrees)
    public float maxVerticalJumpComponent = 0.3f; // Maximum vertical component when looking up
    
    
    [Header("Ledge Alignment")]
    public float alignmentSpeed = 2f;
    public float alignmentDistance = 0.1f; // How close to get to the ledge
    public bool enableAlignment = true;

    [Header("Exiting")] 
     public bool exitingLedge;
    public float exitLedgeTime;
    private float exitLedgeTimer;

    private float timeOnLedge;
    
    public bool holdingLedge;
    
    [Header("Animator")]
    public Animator animator;
    
    // Animator parameter names
    private static readonly int WallJumpTrigger = Animator.StringToHash("WallJump");
    private static readonly int HangingBool = Animator.StringToHash("Hanging");

    private Transform lastLedge;
    private Transform currentLedge;
    
    private RaycastHit hit;
    
    [Tooltip("Assign here if input isn't on this GameObject or a child. Leave empty to auto-find.")]
    [SerializeField] private StarterAssetsInputs _inputOverride;
    private StarterAssetsInputs _input;

    private void Start()
    {
        _input = _inputOverride != null
            ? _inputOverride
            : (GetComponent<StarterAssetsInputs>() ?? GetComponentInChildren<StarterAssetsInputs>() ?? GetComponentInParent<StarterAssetsInputs>());
        if (camera != null)
        {
            cameraComponent = camera.GetComponent<Camera>();
            if (cameraComponent == null)
            {
                cameraComponent = Camera.main;
            }
        }
        else
        {
            cameraComponent = Camera.main;
        }
        
        // Auto-assign animator if not set
        if (animator == null)
        {
            animator = GetComponent<Animator>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }
    }

    private void Update()
    {
        LedgeDetection();
        SubStateMachine();
        UpdateAnimatorParameters();
        
        // Release ledge if player becomes grounded while hanging
        if (holdingLedge && playerController != null && playerController.Grounded)
        {
            ReleaseLedge();
        }
    }

    private void SubStateMachine()
    {
        if (_input == null) return;
        // Legacy input system (commented out)
        // float horizontalInput = Input.GetAxis("Horizontal");
        // float verticalInput = Input.GetAxis("Vertical");
        // bool anyInputKeyPressed = horizontalInput != 0 || verticalInput != 0;
        
        // Modern Unity Input System
        float horizontalInput = _input.move.x;
        float verticalInput = _input.move.y;
        bool anyInputKeyPressed = horizontalInput != 0 || verticalInput != 0;
        
        //--------------------------------- State 1 ---------------------------------
        if (holdingLedge)
        {
            FreezeRigidbodyOnLedge();
            
            timeOnLedge += Time.deltaTime;

            if (timeOnLedge >= minTimeOnLedge && anyInputKeyPressed)
            {
                ReleaseLedge();
            }
            
            if (_input != null && _input.jump) LedgeJump();
            
        }
        //--------------------------------- State 2 ---------------------------------
        
    }
    

    private void LedgeDetection()
    {
        // Skip detection if already holding a ledge - player stays grabbed until they jump or move
        if (holdingLedge) return;
        
        // Skip all detection if grounded - hanging should only happen when airborne
        bool isGrounded = playerController != null && playerController.Grounded;
        if (isGrounded) return;
        
        // Debug visualization
        Debug.DrawRay(transform.position, camera.forward * ledgeDetectionLength, Color.red, 0.1f);
        
        bool ledgeDetected = Physics.SphereCast(camera.transform.position, ledgeSphereCastRadius, camera.forward, out hit, ledgeDetectionLength, ledgeDetectionLayers);
        
        // Fallback: Try regular raycast if spherecast fails
        if (!ledgeDetected)
        {
            RaycastHit rayHit;
            bool rayDetected = Physics.Raycast(camera.transform.position, camera.forward, out rayHit, ledgeDetectionLength, ledgeDetectionLayers);
            if (rayDetected)
            {
                hit = rayHit;
                ledgeDetected = true;
            }
        }
        
        if(!ledgeDetected) return;
        
        // Check if this is the same ledge we just released
        if (hit.transform == lastLedge) return;
        
        // Calculate distance from player to ledge
        float distanceToLedge = Vector3.Distance(transform.position, hit.point);
        
        // Check if ledge is visible in camera view
        bool isLedgeVisible = IsLedgeVisible(hit);
        
        // Double-check grounded status (should already be checked above, but safety check)
        // Only execute grab if ledge is visible AND player is close enough AND not grounded
        if (isLedgeVisible && distanceToLedge < maxLedgeGrabDistance && !isGrounded)
        {
            print("Ledge detected, visible, and close enough - executing grab");
            HoldLedge();
        }
    }
    
    private bool IsLedgeVisible(RaycastHit ledgeHit)
    {
        if (cameraComponent == null) return true; // Fallback: assume visible if no camera
        
        // Check if the hit point is within the camera's view frustum
        Vector3 viewportPoint = cameraComponent.WorldToViewportPoint(ledgeHit.point);
        
        // Point is visible if it's within the viewport bounds (0-1 range) and in front of the camera
        bool isInViewport = viewportPoint.x >= 0 && viewportPoint.x <= 1 && 
                           viewportPoint.y >= 0 && viewportPoint.y <= 1 && 
                           viewportPoint.z > 0;
        
        // Also check if there's a renderer and it's visible
        Renderer renderer = ledgeHit.collider.GetComponent<Renderer>();
        if (renderer != null)
        {
            // Use frustum planes to check if the renderer bounds are visible
            Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(cameraComponent);
            bool isInFrustum = GeometryUtility.TestPlanesAABB(frustumPlanes, renderer.bounds);
            
            return isInViewport && isInFrustum;
        }
        
        return isInViewport;
    }

    private void LedgeJump()
    {
        ReleaseLedge();
        
        // Trigger WallJump animation (for ledge jumps)
        if (animator != null)
        {
            animator.SetTrigger(WallJumpTrigger);
        }
        
        // Get camera forward direction
        Vector3 cameraDirection = camera.forward;
        
        // Check if looking upward
        bool isLookingUp = cameraDirection.y > upwardLookThreshold;
        
        if (isLookingUp)
        {
            // When looking up, clamp the vertical component to prevent straight upward jumps
            // Keep horizontal direction but limit vertical
            Vector3 horizontalDirection = new Vector3(cameraDirection.x, 0, cameraDirection.z).normalized;
            float clampedVertical = Mathf.Clamp(cameraDirection.y, 0f, maxVerticalJumpComponent);
            
            // Combine clamped vertical with horizontal direction
            cameraDirection = horizontalDirection + Vector3.up * clampedVertical;
            cameraDirection.Normalize();
        }
        else
        {
            // For side jumps, weaken vertical component as before
            cameraDirection.y *= 0.2f;
            // Don't normalize - this preserves the weakened Y component effect
        }
        
        // Calculate jump direction (camera direction + consistent upward)
        Vector3 jumpDirection = cameraDirection * jumpForwardForce + Vector3.up * jumpUpwardForce;
        
        // Apply the jump force
        rb.linearVelocity = jumpDirection;
        
        // Clear jump input to prevent multiple jumps
        if (_input != null) _input.jump = false;
    }

    private void HoldLedge()
    {
        bool isGrounded = playerController != null && playerController.Grounded;
        if (isGrounded)
        {
            return;
        }
        
        holdingLedge = true;
        
        currentLedge = hit.transform;
        lastLedge = hit.transform;
        
        rb.useGravity = false;
        rb.linearVelocity = Vector3.zero;

		// Restrict controls and freeze movement while on ledge
		if (playerController != null)
		{
			playerController.SetRestricted(true);
			playerController.ApplyFrozenState(true);
		}
		
		// Update animator - only set to true if not grounded (double check for safety)
		if (animator != null && !isGrounded)
		{
			animator.SetBool(HangingBool, true);
		}
    }

    private void FreezeRigidbodyOnLedge()
    {
        rb.useGravity = false;
        
        if (!enableAlignment || currentLedge == null)
        {
            rb.linearVelocity = Vector3.zero;
            if (playerController)
            {
                playerController.ApplyFrozenState(true);
            }
            return;
        }
        
        // Calculate alignment target position
        Vector3 ledgePosition = currentLedge.position;
        Vector3 playerPosition = transform.position;
        
        // Calculate the ideal position for the player (closer to the ledge to simulate grabbing)
        Vector3 directionToLedge = (ledgePosition - playerPosition).normalized;
        // Move closer to the ledge by subtracting from ledge position
        Vector3 targetPosition = ledgePosition - directionToLedge * alignmentDistance;
        
        // Only align horizontally (X and Z), keep Y position
        targetPosition.y = playerPosition.y;
        
        // Debug visualization
        Debug.DrawLine(playerPosition, targetPosition, Color.green, 0.1f);  
        
        Vector3 directionToTarget = targetPosition - playerPosition;
        float distanceToTarget = directionToTarget.magnitude;
        
        if (distanceToTarget > 0.01f)
        {
            // Smooth movement towards target position
            Vector3 moveDirection = directionToTarget.normalized;
            float moveSpeed = Mathf.Min(alignmentSpeed, distanceToTarget / Time.deltaTime);
            
            // Apply movement force
            rb.linearVelocity = new Vector3(moveDirection.x * moveSpeed, rb.linearVelocity.y, moveDirection.z * moveSpeed);
        }
        else
        {
            // Close enough, freeze horizontal movement
            rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            
            if (playerController)
            {
                playerController.ApplyFrozenState(true);
            }
        }
    }

    private void ReleaseLedge()
    {
        holdingLedge = false;
        timeOnLedge = 0f;

        // Restore player control and unfreeze
        if (playerController)
        {
            playerController.ApplyFrozenState(false);
            playerController.SetRestricted(false);
        }

        rb.useGravity = true;
        
        // Update animator
        if (animator != null)
        {
            animator.SetBool(HangingBool, false);
        }
        
        StopAllCoroutines();
        Invoke("ResetLastLedge", 1f);
    }

    private void ResetLastLedge()
    {
        lastLedge = null;
    }
    
    private void UpdateAnimatorParameters()
    {
        if (animator == null) return;
        
        // Always check grounded first - hanging should NEVER happen when grounded
        bool isGrounded = playerController != null && playerController.Grounded;
        
        // If grounded, force hanging to false (Update() will handle ReleaseLedge() if needed)
        if (isGrounded)
        {
            animator.SetBool(HangingBool, false);
            return;
        }
        
        // Only set Hanging to true if actually hanging AND not grounded
        bool shouldBeHanging = holdingLedge && !isGrounded;
        animator.SetBool(HangingBool, shouldBeHanging);
    }



}
