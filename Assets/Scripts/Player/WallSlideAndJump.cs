using System;
using UnityEngine;
using StarterAssets;
using Player;

public class WallSlideAndJump : MonoBehaviour
{
    
    private GameObject _camera;
    private Rigidbody _rb;
    [SerializeField] private bool _isWallSliding; // Visible in inspector for debugging
    private StarterAssetsInputs _input;
    [Header("References")]
    public PhysicsFPController playerController;
    
    [Header("Animator")]
    public Animator animator;
    
    // Animator parameter names
    private const string WallJumpTrigger = "WallJump";
    private const string WallSlidingBool = "WallSliding";
    private const string AirborneBool = "Airborne";
    
    [Header("Wall Detection")]
    public float sphereRadius = 0.5f;
    public float raycastDistance = 1f;
    public float spherecastDistance = 0.5f;
    public LayerMask raycastMask;
    [Tooltip("Minimum movement speed to trigger wall detection")]
    public float minMovementSpeed = 0.1f;
    [Tooltip("Minimum wall height above base check point to count as wall (avoids small obstacles). Use ~0.5–1 for player height/2. Set 0 to disable.")]
    [Min(0f)]
    public float minWallHeight = 0.5f;
    [Tooltip("Height of the base raycast origin above feet. Used together with minWallHeight for the high check.")]
    public float baseCheckHeight = 0.5f;
    
    [Header("Wall Slide")]
    [Tooltip("Linear damping applied to rigidbody when wall sliding (higher = stronger slide)")]
    public float wallSlideDrag = 15f;
    [Tooltip("Duration to continue wall sliding after entering (seconds). Set to 0 to disable duration-based sliding")]
    public float wallSlideDuration = 3f;
    [Tooltip("Coyote time after exiting wall slide - allows wall jump for this duration (seconds)")]
    public float wallSlideCoyoteTime = 0.5f;
    
    [Header("Wall Jump")] 
    [Tooltip("Vertical force for wall jump (creates upward arc)")]
    public float WallJumpVerticalForce = 8f;
    [Tooltip("Horizontal force for wall jump (creates distance from wall)")]
    public float WallJumpHorizontalForce = 12f;
    [Tooltip("Additional upward force when climbing (facing the wall)")]
    public float WallClimbVerticalForce = 10f;
    [Tooltip("Upward angle for jump direction (0-90 degrees, higher = more upward arc)")]
    public float jumpUpwardAngle = 25f;
    [Tooltip("How much the look direction influences the jump direction (0 = straight away, 1 = full influence)")]
    public float lookDirectionInfluence = 0.5f;
    [Tooltip("Duration to disable movement inputs after wall jump (seconds)")]
    public float inputDisableDuration = 0.1f;
    [Tooltip("Dot product threshold to determine if player is facing the wall (0-1)")]
    public float facingWallThreshold = -0.3f;
    
    private bool _wasGroundedLastFrame;
    private bool _hasLeftGroundAfterJump = false;
    private Vector3 _currentWallNormal;
    private bool _hasWallJumped = false;
    private float _inputDisableTimer = 0f;
    private float _wallSlideTimer = 0f;
    private Vector3 _wallSlideEntryDirection;
    private float _wallSlideCoyoteTimer = 0f;
    private Vector3 _lastWallNormal;
    private bool _spaceHeldLastFrame = false;



    private void Awake()
    {
        _camera = Camera.main.gameObject;
        _rb = GetComponent<Rigidbody>();
        _input = GetComponent<StarterAssetsInputs>();
        
        // Auto-assign player controller if not set
        if (playerController == null)
        {
            playerController = GetComponent<PhysicsFPController>();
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
        UpdateJumpState();
        DetectWall();
        UpdateWallSlideDuration();
        UpdateWallSlideCoyoteTime();
        
        // Safety check: Force exit wall slide if somehow still active while grounded
        if (playerController != null && playerController.Grounded && _isWallSliding)
        {
            ExitWallSlide();
        }
        
        UpdateAnimatorParameters();
    }
    
    private void FixedUpdate()
    {
        // Wall jump with GetKey cause nothing else works apparently
        // Allow wall jump if: (wall sliding OR in coyote time), not grounded, and hasn't already jumped
        bool isGrounded = playerController != null && playerController.Grounded;
        bool canWallJump = (_isWallSliding || _wallSlideCoyoteTimer > 0f) && !isGrounded && !_hasWallJumped;

        // Require a new Space press (edge) to trigger wall jump, so holding Space
        // while entering a wall slide will NOT automatically cause a jump.
        bool spaceCurrentlyHeld = Input.GetKey(KeyCode.Space);
        bool spacePressedThisFrame = spaceCurrentlyHeld && !_spaceHeldLastFrame;

        if (spacePressedThisFrame && canWallJump)
        {
            Vector3 wallNormal = _isWallSliding ? _currentWallNormal : _lastWallNormal;
            WallJump(wallNormal);
            _hasWallJumped = true;
            _wallSlideCoyoteTimer = 0f; // Consume coyote time
        }

        _spaceHeldLastFrame = spaceCurrentlyHeld;

        if(!_isWallSliding && _wallSlideCoyoteTimer <= 0f)
        {
            _hasWallJumped = false;
        }
    }


    private void DetectWall()
    {
        // Immediately exit wall slide if grounded - wall sliding should never happen when grounded
        bool isGrounded = playerController != null && playerController.Grounded;
        if (isGrounded)
        {
            if (_isWallSliding)
            {
                ExitWallSlide();
            }
            return;
        }
        
        // If already wall sliding, check for direction change or let duration handle exit
        if (_isWallSliding)
        {
            return;
        }
        
        Vector3 movementDirection = GetMovementDirection();
        
        if (movementDirection.sqrMagnitude < 0.0001f) return; // Still need some direction to raycast
        
        movementDirection.Normalize();
        
        RaycastHit raycastHit;
        Vector3 raycastOrigin = transform.position + Vector3.up * baseCheckHeight;
        
        if (Physics.Raycast(raycastOrigin, movementDirection, out raycastHit, raycastDistance, raycastMask))
        {
            if (minWallHeight > 0f)
            {
                Vector3 highOrigin = transform.position + Vector3.up * (baseCheckHeight + minWallHeight);
                if (!Physics.Raycast(highOrigin, movementDirection, raycastDistance, raycastMask))
                    return; 
            }
            
            // Raycast hit a wall, now do a spherecast from player position in the same direction
            RaycastHit spherecastHit;
            if (Physics.SphereCast(raycastOrigin, sphereRadius, movementDirection, out spherecastHit, spherecastDistance, raycastMask))
            {
                bool isTouchingWall = spherecastHit.distance <= sphereRadius + 0.15f;
                
                // Check grounded state from player controller
                bool isCurrentlyGrounded = playerController != null && playerController.Grounded;
                
                // ABSOLUTELY DO NOT enter wall slide if grounded - skip this entire block
                if (isCurrentlyGrounded)
                {
                    // Do not proceed with wall slide entry - skip to end of this block
                }
                else if (isTouchingWall && !isCurrentlyGrounded && _hasLeftGroundAfterJump)
                {
                    _currentWallNormal = spherecastHit.normal;
                    if (!_isWallSliding && !isCurrentlyGrounded) 
                    {
                        EnterWallSlide();
                    }
                }
            }
        }
    }
    
    private Vector3 GetMovementDirection()
    {
        // First try to get direction from input
        if (_input && _input.move.magnitude > 0.01f)
        {
            // Movement direction based on player transform (not camera)
            Vector3 moveDirection = transform.right * _input.move.x + transform.forward * _input.move.y;
            return moveDirection;
        }
        
        // Fallback to rigidbody velocity if no input
        if (_rb)
        {
            Vector3 horizontalVelocity = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            return horizontalVelocity;
        }
        
        return Vector3.zero;
    }

    private void EnterWallSlide()
    {
        // Check grounded state from player controller
        bool isGrounded = playerController && playerController.Grounded;
        
        if (isGrounded)
        {
            return;
        }
        
        _isWallSliding = true;
        _rb.linearDamping = wallSlideDrag;
        
        _wallSlideEntryDirection = GetMovementDirection().normalized;
        _wallSlideTimer = wallSlideDuration > 0f ? wallSlideDuration : float.MaxValue; // Use MaxValue if duration is disabled
        
        
        // Update animator - should always be false if grounded due to check above
        if (animator && !isGrounded)
        {
            animator.SetBool(WallSlidingBool, true);
        }
    }

    private void ExitWallSlide()
    {
        _isWallSliding = false;
        _rb.linearDamping = 0f;
        _wallSlideTimer = 0f;
        
        // Store wall normal for coyote time
        _lastWallNormal = _currentWallNormal;
        
        bool isGrounded = playerController && playerController.Grounded;
        if (!isGrounded)
        {
            _wallSlideCoyoteTimer = wallSlideCoyoteTime;
            Debug.Log("Wall Slide: EXITED - Drag reset to 0, Coyote time started");
        }
        else
        {
            _wallSlideCoyoteTimer = 0f;
            Debug.Log("Wall Slide: EXITED (grounded) - Drag reset to 0, No coyote time");
        }
        
        // Update animator immediately (exit animation)
        if (animator)
        {
            animator.SetBool(WallSlidingBool, false);
        }
    }
    
    private void UpdateJumpState()
    {
        bool isGrounded = playerController && playerController.Grounded;
        
        if (_wasGroundedLastFrame && !isGrounded)
        {
            _hasLeftGroundAfterJump = true;
        }
        if (isGrounded)
        {
            _hasLeftGroundAfterJump = false;
        }
        _wasGroundedLastFrame = isGrounded;
    }

    // COMMENTED: no longer require pressing key in direction of wall to stay in wall slide
    private void CheckForDirectionChange()
    {
        // if (!_isWallSliding) return;
        //
        // Vector3 currentDirection = GetMovementDirection().normalized;
        //
        // // If player is inputting a significantly different direction, exit wall slide
        // if (currentDirection.magnitude > 0.1f && _wallSlideEntryDirection.magnitude > 0.1f)
        // {
        //     float dotProduct = Vector3.Dot(currentDirection, _wallSlideEntryDirection);
        //     // If direction changed by more than ~45 degrees (dot < 0.7), exit wall slide
        //     if (dotProduct < 0.7f)
        //     {
        //         ExitWallSlide();
        //     }
        // }
    }
    
    private void UpdateWallSlideDuration()
    {
        if (!_isWallSliding) return;
        
        // Decrease timer
        if (_wallSlideTimer > 0f && _wallSlideTimer < float.MaxValue)
        {
            _wallSlideTimer -= Time.deltaTime;
            
            // Exit if duration expired
            if (_wallSlideTimer <= 0f)
            {
                ExitWallSlide();
            }
        }
    }
    
    private void UpdateWallSlideCoyoteTime()
    {
        // Decrease coyote timer
        if (_wallSlideCoyoteTimer > 0f)
        {
            _wallSlideCoyoteTimer -= Time.deltaTime;
            
            // Reset if grounded (can't coyote jump from ground)
            bool isGrounded = playerController != null && playerController.Grounded;
            if (isGrounded)
            {
                _wallSlideCoyoteTimer = 0f;
            }
        }
    }
    
    private void WallJump(Vector3 wallNormal)
    {
        _isWallSliding = false;
        _rb.linearDamping = 0f;
        _wallSlideTimer = 0f;
        _wallSlideCoyoteTimer = 0f; // Consume coyote time
        
        // Clear vertical velocity to avoid "bumping" feeling and ensure smooth jump
        Vector3 currentVelocity = _rb.linearVelocity;
        _rb.linearVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);

        Vector3 playerForward = _camera.transform.forward;
        Vector3 playerForwardHorizontal = new Vector3(playerForward.x, 0f, playerForward.z).normalized;
        
        // Get wall normal direction (horizontal only)
        Vector3 wallNormalHorizontal = new Vector3(wallNormal.x, 0f, wallNormal.z).normalized;

        float dotProduct = Vector3.Dot(playerForward, wallNormal);
        bool isFacingWall = dotProduct < facingWallThreshold; // Negative means facing towards wall
        
        Vector3 horizontalJumpDirection = (wallNormalHorizontal + playerForwardHorizontal * lookDirectionInfluence).normalized;

        float angleRad = jumpUpwardAngle * Mathf.Deg2Rad;
        Vector3 jumpDirection = (horizontalJumpDirection + Vector3.up * Mathf.Tan(angleRad)).normalized;
        
        // Calculate forces
        float verticalForce = isFacingWall ? WallClimbVerticalForce : WallJumpVerticalForce;
        
        Vector3 totalForce = horizontalJumpDirection * WallJumpHorizontalForce + Vector3.up * verticalForce;
        
        _rb.AddForce(totalForce, ForceMode.Impulse);
        
        Debug.Log($"Wall Jump: Vertical={verticalForce}, Horizontal={WallJumpHorizontalForce}, Angle={jumpUpwardAngle}°");
        
        // Trigger WallJump animation
        if (animator != null)
        {
            animator.SetTrigger(WallJumpTrigger);
        }
        
        // StartInputDisable();
    }
    
    private void StartInputDisable()
    {
        _inputDisableTimer = inputDisableDuration;
        _input.move = Vector2.zero;
    }
    
    private void UpdateInputDisable()
    {
        if (_inputDisableTimer > 0f)
        {
            _inputDisableTimer -= Time.deltaTime;
            _input.move = Vector2.zero; // Keep movement disabled
        }
    }
    
    private void UpdateAnimatorParameters()
    {
        if (!animator) return;
        
        bool isGrounded = playerController && playerController.Grounded;
        
        // Update Airborne parameter - inverse of grounded (airborne = !grounded)
        bool isAirborne = !isGrounded;
        animator.SetBool(AirborneBool, isAirborne);
        
        if (isGrounded)
        {
            // If somehow still wall sliding while grounded, exit it
            if (_isWallSliding)
            {
                ExitWallSlide();
            }
            animator.SetBool(WallSlidingBool, false);
            return;
        }
        
        // Only set to true if actually wall sliding AND not grounded (airborne)
        bool shouldBeWallSliding = _isWallSliding && !isGrounded;
        animator.SetBool(WallSlidingBool, shouldBeWallSliding);
    }


}
