using System;
using MoreMountains.Feedbacks;
using StarterAssets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

#endif
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Player
{
	[RequireComponent(typeof(Rigidbody))]
#if ENABLE_INPUT_SYSTEM
	[RequireComponent(typeof(PlayerInput))]
#endif
	public class PhysicsFPController : MonoBehaviour
	{
		[Header("Player")]
		public float MoveSpeed = 4.0f;
		public float SprintSpeed = 6.0f;
		public float RotationSpeed = 1.0f;
		public float JumpHeight = 8f;
		[Tooltip("Time after leaving a platform during which you can still perform a jump (coyote time). 0 = disabled.")]
		public float CoyoteTime = 0.5f;
		[Tooltip("Extra gravity applied after the apex of a jump to make the character fall slightly faster (Mario-style). 0 = disabled.")]
		public float ExtraFallGravityScale = 0.5f;
		public float DoubleJumpHeight = 1.0f;
		[Tooltip("Extra upward force applied each physics frame while jump is held during ascent (higher/longer jump). 0 = disabled.")]
		public float LongJumpHoldForce = 15f;
		[Tooltip("Maximum duration (seconds) after jump during which holding jump can add extra height. 0 = disabled.")]
		public float LongJumpHoldTime = 0.2f;
		public float AirDrag = 2f;
		[Tooltip("No double jump when false.")]
		public bool EnableDoubleJump = false;

		[Header("Physics Movement")]
		[Tooltip("How quickly horizontal speed reaches target (higher = snappier acceleration).")]
		public float MoveForce = 8f;
		[Tooltip("How quickly horizontal speed reaches target when sprinting.")]
		public float SprintForce = 12f;
		public float AirControl = 0.3f;
		public float MaxSprintSpeed = 15f;

		[Header("Speed-Based Modifiers")]
		[Tooltip("Extra horizontal boost applied when jumping while moving. Scales with current horizontal speed.")]
		public float RunJumpHorizontalBoost = 2f;
		[Tooltip("How strongly current speed scales the extra horizontal jump boost (0 = no scaling, 1 = full scaling).")]
		public float RunJumpSpeedScale = 0.5f;
		[Tooltip("Extra slide speed gained from current movement speed when starting a slide.")]
		public float SlideSpeedFromCurrentSpeedMultiplier = 0.5f;
		[Tooltip("Short, additional boost applied in slide direction when the slide starts.")]
		public float SlideStartBoost = 1.5f;

		[Header("Landing")]
		[Tooltip("Duration after landing during which extra friction is applied to reduce slide.")]
		public float LandingGraceDuration = 0.2f;
		[Tooltip("One-time horizontal speed added in landing direction when landing. 0 = no boost.")]
		public float LandingBoostSpeed = 1.5f;
		[Tooltip("Extra horizontal damping right after landing (higher = stickier landing, less slide).")]
		public float LandingFriction = 12f;

		[Header("Sprint Ramp")]
		[Tooltip("Time (seconds) of moving while sprinting to go from walk speed to max sprint speed.")]
		public float SprintRampUpTime = 1f;
		[Tooltip("Time (seconds) to lose sprint buildup when stopping sprint or movement. 0 = instant.")]
		public float SprintRampDownTime = 0.5f;



		[Header("Slide")]
		public float SlideDuration = 1.0f;
		public float SlideCameraHeight = -0.5f;
		public float SlideCameraTransitionSpeed = 5.0f;
		public float SlideColliderHeight = 0.5f;

		public float WallAngleThreshold = 60f;
		public float WallDetectionDistance = 0.6f;



		[Header("Dash")]
		public float DashForce = 25f;
		public float DashDuration = 0.2f;
		public float DashCooldown = 1.0f;
		private bool _previousDashInput = false;


		[Header("Player Grounded")]
		public bool Grounded = true;
		public float GroundedRayDistance = 0.2f;
		public LayerMask GroundLayers;

		[Header("Cinemachine")]
		public GameObject CinemachineCameraTarget;
		public float TopClamp = 90.0f;
		public float BottomClamp = -90.0f;

		[Header("Feedbacks Feel")]
		public MMF_Player dashFeedback;
		public MMF_Player jumpFeedback;
		public MMF_Player doubleJumpFeedback;

		[Header("Animator")]
		public Animator animator;

		[Header("Debug - Camera Raycast")]
		[Tooltip("When true, pressing the key below casts a ray forward from the camera and logs the hit object.")]
		public bool EnableCameraRaycastDebug = true;
		[Tooltip("Key to trigger the debug raycast (cast forward from camera and log/select hit).")]
		public KeyCode CameraRaycastDebugKey = KeyCode.F8;
		[Tooltip("Max distance for the debug raycast.")]
		public float CameraRaycastDebugDistance = 5f;
		/// <summary>Last GameObject hit by the debug camera raycast (for quick access in inspector or code).</summary>
		[HideInInspector] public GameObject LastCameraRaycastHitObject;
		/// <summary>Last RaycastHit from the debug camera raycast.</summary>
		[HideInInspector] public RaycastHit LastCameraRaycastHit;

		// Animator parameter names
		private static readonly int JumpTrigger = Animator.StringToHash("Jump");
		private static readonly int IsSlidingBool = Animator.StringToHash("isSliding");

		// Internal variables
		private float _cinemachineTargetPitch;
		private float _rotationVelocity;
		private float _verticalVelocity;

		private float _jumpTimeoutDelta;
		public float JumpTimeout = 0.1f;
		public float FallTimeout = 0.15f;

		// Jump system
		private bool _hasDoubleJumped = false;
		private bool _jumpInputPressed = false;
		private bool _previousJumpInput = false;
		private bool _hasJumped = false;
		private bool _jumpRequested = false; // Flag to request jump from FixedUpdate
		private float _coyoteTimeRemaining = 0f; // Coyote jump: can still jump shortly after leaving ground
		private float _longJumpTimeRemaining = 0f; // Timer window for hold-to-jump-higher

		// Slide system
		private bool _isSliding = false;
		private float _slideTimer = 0.0f;
		private Vector3 _slideDirection;
		private float _originalCameraHeight;
		private bool _slideRequested = false;
		private float _initialSlideSpeed = 0f;
		private CapsuleCollider _collider;
		private float _originalColliderHeight;
		private Vector3 _originalColliderCenter;

		// Dash system
		private bool _isDashing = false;
		private bool _dashRequested = false;
		private bool _canDash = true;
		private Vector3 _dashDirection;
		private float _dashTimer = 0f;
		private float _dashCooldownTimer = 0f;

		// Landing: preserve velocity
		private float _landingGraceTimer = 0f;
		private float _landingHorizontalSpeed = 0f;
		private Vector3 _landingHorizontalDirection = Vector3.forward;

		// Sprint ramp: 0 = walk only, 1 = full sprint (reached after SprintRampUpTime of moving while sprinting)
		private float _sprintBuildup = 0f;

		// State handler
		public bool restricted = false; // when true, ignore player inputs
		public bool unlimitedMaxVelocity = false; // when true, movement won't cap target speed and will use force-based accel
		private bool _isFrozen = false; // when true, fully freeze rb movement

#if ENABLE_INPUT_SYSTEM
		private PlayerInput _playerInput;
#endif
		private Rigidbody _rigidbody;
		private StarterAssetsInputs _input;

		private const float _threshold = 0.01f;
		private Vector3 _lastMoveDirection = Vector3.zero;

		private bool IsCurrentDeviceMouse
		{
			get
			{
#if ENABLE_INPUT_SYSTEM
				return _playerInput != null && _playerInput.currentControlScheme == "KeyboardMouse";
#else
				return false;
#endif
			}
		}

		private void Start()
		{
			_rigidbody = GetComponent<Rigidbody>();
			_input = GetComponent<StarterAssetsInputs>() ?? GetComponentInChildren<StarterAssetsInputs>();
#if ENABLE_INPUT_SYSTEM
			_playerInput = GetComponent<PlayerInput>() ?? GetComponentInChildren<PlayerInput>();
#endif
			ApplyFrozenState(false);
			_jumpTimeoutDelta = JumpTimeout;

			if (CinemachineCameraTarget != null)
				_originalCameraHeight = CinemachineCameraTarget.transform.localPosition.y;

			// Get and store original collider properties from child object
			_collider = GetComponentInChildren<CapsuleCollider>();
			if (_collider != null)
			{
				_originalColliderHeight = _collider.height;
				_originalColliderCenter = _collider.center;
			}

			// Configure rigidbody
			_rigidbody.freezeRotation = true;
			_rigidbody.useGravity = true;
			_rigidbody.mass = 10f;
			_rigidbody.linearDamping = 0f; // No automatic damping
			_rigidbody.angularDamping = 5f; // Prevent unwanted rotation

			// Auto-assign animator if not set - check children first (model), then parent
			if (animator == null)
			{
				animator = GetComponentInChildren<Animator>();
				if (animator == null)
				{
					animator = GetComponent<Animator>();
				}
			}

			// Disable root motion to prevent animations from moving the character
			// Movement is controlled by the physics system instead
			if (animator != null)
			{
				animator.applyRootMotion = false;
			}
		}

		private void Update()
		{
			if (_isFrozen)
			{
				return; // skip all gameplay updates when frozen
			}

			// Tick down landing grace timer
			if (_landingGraceTimer > 0f) _landingGraceTimer -= Time.deltaTime;

			HandleSlideInput();
			GroundedCheck();
			HandleJumpInput(); // Check for jump input in Update
			DoubleJump();
			UpdateSlide();
			HandleDashInput();
			UpdateDash();
			UpdateSprintBuildup();
			UpdateAnimatorParameters();

			if (EnableCameraRaycastDebug && UnityEngine.Input.GetKeyDown(CameraRaycastDebugKey))
				DebugCameraRaycast();


			if (Input.GetKeyDown(KeyCode.I))
			{
				SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
			}
		}

		private void FixedUpdate()
		{
			if (_isFrozen)
			{
				return; // do not move while frozen
			}
			JumpAndGravity(); // Handle jump in FixedUpdate for consistent physics
			LongJumping();
			ApplyApexFallBoost(); // Slightly faster fall after the jump apex
			Move();
		}

		private void LateUpdate()
		{
			CameraRotation();
		}

		// ------------------------ SLIDE LOGIC ------------------------
		private void HandleSlideInput()
		{
			if (_input == null || restricted) { return; }

			// Request slide when both sprint and slide are pressed (only once per press)
			if (_input.slide && _input.sprint && !_slideRequested && !_isSliding)
			{
				_slideRequested = true;
				Debug.Log("Slide requested!");
			}

			// Don't cancel request when input is released - let the slide complete naturally
			// The request will be consumed when the slide starts or conditions fail
		}

		private void UpdateSlide()
		{
			float currentHorizontalSpeed = new Vector3(_rigidbody.linearVelocity.x, 0f, _rigidbody.linearVelocity.z).magnitude;

			if (_slideRequested && CanStartSlide())
			{
				StartSlide();
				_slideRequested = false;
			}
			else if (_slideRequested && !CanStartSlide())
			{
				// Reset request if conditions aren't met (prevents infinite requests)
				_slideRequested = false;
				Debug.Log("Slide request cancelled - conditions not met");
			}

			if (_isSliding)
			{
				_slideTimer += Time.deltaTime;

				// End slide when duration is up or input is released
				if (_slideTimer >= SlideDuration || !(restricted ? false : _input.sprint) || !(restricted ? false : _input.slide))
				{
					EndSlide();
				}
				else
				{
					// Always apply slide movement - it will handle speed decay internally
					SlideMovement();
				}
			}

			UpdateSlideCameraPosition();
		}

		private bool CanStartSlide()
		{
			// Simplified: only check if we're not already sliding
			if (_isSliding)
			{
				Debug.Log($"CanStartSlide: Already sliding (_isSliding={_isSliding})");
				return false;
			}

			Debug.Log("CanStartSlide: Conditions met - can start slide");
			return true;
		}

		private void StartSlide()
		{
			_isSliding = true;
			_slideTimer = 0.0f;
			print("StartSlide");

			// Capture current horizontal speed
			Vector3 currentVelocity = _rigidbody.linearVelocity;
			Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
			_initialSlideSpeed = horizontalVelocity.magnitude;

			// If no current speed, use sprint speed as fallback
			if (_initialSlideSpeed < 0.1f)
			{
				_initialSlideSpeed = SprintSpeed;
			}

			// Scale slide speed from current speed so faster movement = faster slide
			float referenceSpeed = MaxSprintSpeed > 0f ? MaxSprintSpeed : 10f;
			float speedFactor = Mathf.Clamp01(_initialSlideSpeed / referenceSpeed);
			_initialSlideSpeed += _initialSlideSpeed * SlideSpeedFromCurrentSpeedMultiplier * speedFactor;

			Vector3 moveInput = new Vector3(_input.move.x, 0f, _input.move.y).normalized;
			if (moveInput != Vector3.zero)
			{
				_slideDirection = transform.right * _input.move.x + transform.forward * _input.move.y;
				_slideDirection.Normalize();
			}
			else
			{
				_slideDirection = transform.forward;
			}

			// Apply a short, additional boost at slide start in the slide direction
			if (_slideDirection.sqrMagnitude > 0.0001f && SlideStartBoost > 0f)
			{
				Vector3 slideBoostDir = _slideDirection.normalized;
				float boostReference = MaxSprintSpeed > 0f ? MaxSprintSpeed : 10f;
				float boostSpeedFactor = Mathf.Clamp01(horizontalVelocity.magnitude / boostReference);
				Vector3 boostVelocity = slideBoostDir * (SlideStartBoost * boostSpeedFactor);
				_rigidbody.linearVelocity += new Vector3(boostVelocity.x, 0f, boostVelocity.z);
			}

			print($"Initial slide speed: {_initialSlideSpeed}");

			// Reduce collider height for slide
			if (_collider != null)
			{
				_collider.height = SlideColliderHeight;
				_collider.center = new Vector3(_originalColliderCenter.x, _originalColliderCenter.y - (_originalColliderHeight - SlideColliderHeight) * 0.5f, _originalColliderCenter.z);
			}
		}

		private void EndSlide()
		{
			_isSliding = false;
			_slideTimer = 0.0f;

			// Restore original collider size
			if (_collider != null)
			{
				_collider.height = _originalColliderHeight;
				_collider.center = _originalColliderCenter;
			}
		}

		private void UpdateSlideCameraPosition()
		{
			if (CinemachineCameraTarget == null) return;

			float targetHeight = _isSliding ? _originalCameraHeight + SlideCameraHeight : _originalCameraHeight;
			Vector3 currentPos = CinemachineCameraTarget.transform.localPosition;
			float newHeight = Mathf.Lerp(currentPos.y, targetHeight, Time.deltaTime * SlideCameraTransitionSpeed);
			CinemachineCameraTarget.transform.localPosition = new Vector3(currentPos.x, newHeight, currentPos.z);
		}

		// ------------------------ DASH ------------------------
		private void HandleDashInput()
		{
			if (restricted) { return; }
			bool currentDashInput = _input != null ? _input.dash : false;
			bool dashPressedThisFrame = currentDashInput && !_previousDashInput;
			_previousDashInput = currentDashInput;

			if (dashPressedThisFrame && _canDash)
			{
				_dashRequested = true;
			}
		}


		private void UpdateDash()
		{
			if (_dashRequested && !_isDashing && _canDash)
			{
				StartDash();
				_dashRequested = false;
			}

			if (_isDashing)
			{
				_dashTimer -= Time.deltaTime;
				if (_dashTimer <= 0f)
				{
					EndDash();
				}
			}

		}
		public bool CanDash()
		{
			return _canDash;
		}



		private void StartDash()
		{
			_isDashing = true;
			_dashTimer = DashDuration;
			_canDash = false;
			_dashCooldownTimer = DashCooldown;

			Vector3 moveInput = restricted ? Vector3.zero : new Vector3(_input.move.x, 0f, _input.move.y);
			_dashDirection = moveInput.sqrMagnitude > 0.01f ? transform.TransformDirection(moveInput.normalized) : transform.forward;


			_rigidbody.AddForce(_dashDirection * DashForce, ForceMode.Impulse);


			if (_input != null)
			{
				_input.ConsumeDash();
			}

			if (dashFeedback)
			{
				dashFeedback.PlayFeedbacks();
			}
		}




		private void EndDash()
		{
			_isDashing = false;
		}


		public void RefillDash()
		{
			if (_canDash) return; // déjà dispo
			_canDash = true;
		}




		// ------------------------ OTHER MOVEMENT ------------------------
		private void GroundedCheck()
		{
			bool wasGrounded = Grounded;

			// Cast from the capsule collider (child) position so ground check follows the actual character volume
			Vector3 rayOrigin;
			if (_collider != null)
				rayOrigin = _collider.transform.TransformPoint(_collider.center) + Vector3.up * 0.1f;
			else
				rayOrigin = transform.position + Vector3.up * 0.1f;
			Vector3 rayDirection = Vector3.down;
			float rayDistance = GroundedRayDistance + 0.25f; // Extra buffer so slopes register grounded sooner

			Debug.DrawRay(rayOrigin, rayDirection * rayDistance, Color.red, 0.1f);

			RaycastHit hit;
			Grounded = Physics.Raycast(rayOrigin, rayDirection, out hit, rayDistance, GroundLayers, QueryTriggerInteraction.Ignore);

			// Additional check: ensure the hit point is close enough to the player's feet (lenient for slopes)
			if (Grounded)
			{
				float distanceToGround = hit.distance;
				float maxDistance = GroundedRayDistance + 0.2f; // Slightly more lenient so slopes count as grounded
				if (distanceToGround > maxDistance)
				{
					Grounded = false;
				}
			}

			// Debug visualization
			Debug.DrawRay(rayOrigin, rayDirection * rayDistance, Grounded ? Color.green : Color.red, 0.1f);

			// Coyote time: when leaving ground by walking off (not by jumping), grant a short window to still jump
			if (wasGrounded && !Grounded && CoyoteTime > 0f && !_hasJumped)
			{
				_coyoteTimeRemaining = CoyoteTime;
				Debug.Log($"[Jump] GroundedCheck: COYOTE GRANTED | wasGrounded={wasGrounded} Grounded={Grounded} _hasJumped={_hasJumped} _coyoteTimeRemaining={_coyoteTimeRemaining:F2}");
			}
			if (Grounded)
			{
				_coyoteTimeRemaining = 0f;
			}
			if (!Grounded && _coyoteTimeRemaining > 0f)
			{
				_coyoteTimeRemaining -= Time.deltaTime;
			}

			// Just landed: play feedback, preserve velocity and optionally apply one-time landing boost
			if (Grounded && !wasGrounded)
			{
				if (_input != null) _input.jump = false; // So next jump requires a new press (avoids re-jump from held key)
				_longJumpTimeRemaining = 0f; // End hold window when we land
				Vector3 horizontalVel = new Vector3(_rigidbody.linearVelocity.x, 0f, _rigidbody.linearVelocity.z);
				_landingHorizontalSpeed = horizontalVel.magnitude;
				_landingHorizontalDirection = _landingHorizontalSpeed > 0.01f ? horizontalVel.normalized : transform.forward;
				_landingGraceTimer = LandingGraceDuration;

				if (LandingBoostSpeed > 0f && _landingHorizontalDirection.sqrMagnitude > 0.0001f)
				{
					Vector3 boost = _landingHorizontalDirection * LandingBoostSpeed;
					_rigidbody.linearVelocity += new Vector3(boost.x, 0f, boost.z);
				}

				Debug.Log($"[Jump] GroundedCheck: LANDED | wasGrounded={wasGrounded} Grounded={Grounded} _hasJumped(before)={_hasJumped}");
				if (_hasJumped && jumpFeedback != null)
				{
					jumpFeedback.PlayFeedbacks();
				}
			}
			// Clear _hasJumped when grounded AND not moving up (so we're truly standing/landing, not the frame right after a jump)
			// This fixes stuck _hasJumped when the "landed" transition is missed (e.g. slopes, timing)
			if (Grounded && _rigidbody.linearVelocity.y <= 0f)
			{
				_hasJumped = false;
			}
		}

		private void CameraRotation()
		{
			if (_input == null || CinemachineCameraTarget == null) return;
			// if (restricted) { return; }
			if (_input.look.sqrMagnitude >= _threshold)
			{
				float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;
				_cinemachineTargetPitch += _input.look.y * RotationSpeed * deltaTimeMultiplier;
				_rotationVelocity = _input.look.x * RotationSpeed * deltaTimeMultiplier;
				_cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);
				CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(_cinemachineTargetPitch, 0f, 0f);
				transform.Rotate(Vector3.up * _rotationVelocity);
			}
		}

		private void Move()
		{
			if (_input == null) return;
			// Get input with validation
			Vector2 input = restricted ? Vector2.zero : _input.move;

			// Validate input to prevent NaN
			if (float.IsNaN(input.x) || float.IsInfinity(input.x)) input.x = 0f;
			if (float.IsNaN(input.y) || float.IsInfinity(input.y)) input.y = 0f;

			bool isSprinting = _input.sprint && !_input.slide;

			// Get current velocity with validation
			Vector3 currentVelocity = _rigidbody.linearVelocity;
			//this is mandatory else the slide is never dectected for some reason
			if (float.IsNaN(currentVelocity.x) || float.IsInfinity(currentVelocity.x)) currentVelocity.x = 0f;
			if (float.IsNaN(currentVelocity.y) || float.IsInfinity(currentVelocity.y)) currentVelocity.y = 0f;
			if (float.IsNaN(currentVelocity.z) || float.IsInfinity(currentVelocity.z)) currentVelocity.z = 0f;

			Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);

			// Don't apply normal movement when sliding - let SlideMovement handle it
			if (_isSliding)
			{
				// Slide movement is handled in UpdateSlide() -> SlideMovement()
				return;
			}
			else
			{
				HandleNormalMovement(input, isSprinting, currentVelocity);
			}
		}


		private void SlideMovement()
		{
			float slideProgress = _slideTimer / SlideDuration; // Changed: now counts up from 0 to 1

			// Calculate speed decay over time (start at 100%, end at 0%)
			float speedMultiplier = Mathf.Lerp(1.0f, 0.0f, slideProgress);
			float currentSlideSpeed = _initialSlideSpeed * speedMultiplier;

			// Set velocity directly to maintain exact speed
			Vector3 currentVelocity = _rigidbody.linearVelocity;
			Vector3 targetVelocity = _slideDirection * currentSlideSpeed;

			// Apply the target velocity directly (no lerping)
			Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
			Vector3 newHorizontalVelocity = targetVelocity;

			// Preserve Y velocity for gravity
			_rigidbody.linearVelocity = new Vector3(newHorizontalVelocity.x, currentVelocity.y, newHorizontalVelocity.z);
		}

		private void HandleJumpInput()
		{
			if (_input == null || restricted) { return; }
			// Request jump while holding when (grounded or coyote) and we haven't used this ground touch yet
			bool canCoyoteJump = CoyoteTime > 0f && _coyoteTimeRemaining > 0f;
			bool canJump = Grounded || canCoyoteJump;
			bool wouldRequest = canJump && _input.jump && !_hasJumped;
			if (wouldRequest)
			{
				_jumpRequested = true;
			}

		}

		private void LongJumping()
		{
			if (Grounded || LongJumpHoldForce <= 0f || LongJumpHoldTime <= 0f) return;
			if (_longJumpTimeRemaining <= 0f) return;

#if ENABLE_INPUT_SYSTEM
			// Use actual key state so release is detected even when Send Messages doesn't fire OnJump(false)
			if (_playerInput == null) return;
			InputActionMap map = _playerInput.currentActionMap;
			if (map == null) return;
			InputAction jumpAction = map.FindAction("Jump", false);
			if (jumpAction == null || !jumpAction.IsPressed()) return;
#else
			if (!_input.jump) return;
#endif

			if (_rigidbody.linearVelocity.y <= 0f) return;

			_rigidbody.AddForce(new Vector3(0f, LongJumpHoldForce, 0f), ForceMode.Force);
			_longJumpTimeRemaining -= Time.fixedDeltaTime;
		}

		private void JumpAndGravity()
		{
			if (restricted) { return; }

			bool canCoyoteJump = CoyoteTime > 0f && _coyoteTimeRemaining > 0f;
			bool canExecute = _jumpRequested && (Grounded || canCoyoteJump);
			// Clear jump request when in air and not in coyote
			if (!Grounded && !canCoyoteJump)
			{
				_jumpRequested = false;
			}

			// Process jump request in FixedUpdate for consistent physics (ground or coyote)
			if (canExecute)
			{
				// Calculate jump velocity using physics formula: v = sqrt(2 * g * h)
				// This ensures consistent jump height regardless of frame rate
				float gravityMagnitude = Mathf.Abs(Physics.gravity.y);
				if (gravityMagnitude <= 0f) gravityMagnitude = 9.81f; // Fallback

				float jumpVelocity = Mathf.Sqrt(2f * gravityMagnitude * JumpHeight);

				// Get current velocity and preserve horizontal components
				Vector3 currentVel = _rigidbody.linearVelocity;

				// Set velocity directly (consistent with double jump approach)
				_rigidbody.linearVelocity = new Vector3(currentVel.x, jumpVelocity, currentVel.z);

				// Apply an extra horizontal boost based on current speed and movement direction
				Vector3 horizontalVel = new Vector3(currentVel.x, 0f, currentVel.z);
				float horizontalSpeed = horizontalVel.magnitude;
				if (horizontalSpeed > 0.1f && RunJumpHorizontalBoost > 0f)
				{
					float referenceSpeed = MaxSprintSpeed > 0f ? MaxSprintSpeed : 10f;
					float speedFactor = Mathf.Clamp01(horizontalSpeed / referenceSpeed);

					// Prefer the last move direction; fall back to current horizontal velocity
					Vector3 boostDirection = _lastMoveDirection.sqrMagnitude > 0.0001f
						? _lastMoveDirection.normalized
						: (horizontalVel.sqrMagnitude > 0.0001f ? horizontalVel.normalized : transform.forward);

					float scaledBoost = RunJumpHorizontalBoost * Mathf.Lerp(1f, 1f + RunJumpSpeedScale, speedFactor);
					Vector3 extraHorizontal = boostDirection * scaledBoost;

					Vector3 boostedVel = _rigidbody.linearVelocity;
					boostedVel.x += extraHorizontal.x;
					boostedVel.z += extraHorizontal.z;
					_rigidbody.linearVelocity = boostedVel;
				}

				_hasJumped = true;
				_jumpRequested = false;
				_coyoteTimeRemaining = 0f; // Consume coyote so we don't get a free double jump
										   // Start long-jump hold window so holding jump shortly after takeoff adds extra height
				_longJumpTimeRemaining = LongJumpHoldTime;

				// Trigger Jump animation
				if (animator && animator.runtimeAnimatorController)
				{
					if (HasParameter("Jump"))
					{
						animator.SetTrigger(JumpTrigger);
					}
				}
			}
		}

		private void ApplyApexFallBoost() // Mario-style boost to have a better feeling upon reaching the topmost point in the jump
		{
			if (restricted) return;
			if (Grounded) return;
			if (ExtraFallGravityScale <= 0f) return;

			Vector3 vel = _rigidbody.linearVelocity;

			// Only when actually falling (past the apex)
			if (vel.y < 0f)
			{
				float extraGravityY = Physics.gravity.y * ExtraFallGravityScale;
				vel.y += extraGravityY * Time.fixedDeltaTime;
				_rigidbody.linearVelocity = vel;
			}
		}

		private void DoubleJump()
		{
			if (_input == null || restricted) { return; }
			_jumpInputPressed = _input.jump && !_previousJumpInput;
			_previousJumpInput = _input.jump;

			if (EnableDoubleJump && !Grounded && _jumpInputPressed && !_hasDoubleJumped)
			{
				// Calculate double jump velocity with validation
				float gravityMagnitude = Mathf.Abs(Physics.gravity.y);
				if (float.IsNaN(gravityMagnitude) || gravityMagnitude <= 0f) gravityMagnitude = 9.81f;

				_verticalVelocity = Mathf.Sqrt(DoubleJumpHeight * -2f * gravityMagnitude);

				// Validate jump velocity
				if (float.IsNaN(_verticalVelocity) || float.IsInfinity(_verticalVelocity))
				{
					_verticalVelocity = 3f; // Fallback value for double jump
				}

				// Get current velocity and validate
				Vector3 currentVel = _rigidbody.linearVelocity;
				if (float.IsNaN(currentVel.x)) currentVel.x = 0f;
				if (float.IsNaN(currentVel.z)) currentVel.z = 0f;

				_rigidbody.linearVelocity = new Vector3(currentVel.x, _verticalVelocity, currentVel.z);
				_hasDoubleJumped = true;
				_input.jump = false;
			}
			// Don't clear _input.jump every frame in air so LongJumping can see "held"; we clear on land in GroundedCheck instead
		}


		private void UpdateSprintBuildup()
		{
			if (_input == null) return;
			Vector2 input = restricted ? Vector2.zero : _input.move;
			bool isSprinting = _input.sprint && !_input.slide;
			bool hasMoveInput = input.magnitude > 0.01f;

			if (hasMoveInput && isSprinting)
			{
				float rampUp = SprintRampUpTime > 0f ? (Time.deltaTime / SprintRampUpTime) : 1f;
				_sprintBuildup = Mathf.Min(1f, _sprintBuildup + rampUp);
			}
			else
			{
				if (SprintRampDownTime <= 0f)
					_sprintBuildup = 0f;
				else
					_sprintBuildup = Mathf.Max(0f, _sprintBuildup - Time.deltaTime / SprintRampDownTime);
			}
		}

		private void HandleNormalMovement(Vector2 input, bool isSprinting, Vector3 currentVelocity)
		{
			Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);

			// Calculate movement direction
			Vector3 moveDirection = transform.right * input.x + transform.forward * input.y;
			if (moveDirection.magnitude > 0.01f)
			{
				moveDirection.Normalize();
			}
			else
			{
				moveDirection = Vector3.zero;
			}

			// Remember last meaningful move direction so jumps can use it for horizontal boost
			if (moveDirection.sqrMagnitude > 0.0001f)
			{
				_lastMoveDirection = moveDirection;
			}
			else if (horizontalVelocity.magnitude > 0.1f)
			{
				// Fall back to current horizontal velocity direction if there is one
				_lastMoveDirection = horizontalVelocity.normalized;
			}

			// Target speed: walk = MoveSpeed; sprint = ramp from MoveSpeed to SprintSpeed over SprintRampUpTime
			float targetSpeed = 0f;
			if (input.magnitude > 0.01f)
			{
				targetSpeed = Mathf.Lerp(MoveSpeed, SprintSpeed, _sprintBuildup);
			}

			// Calculate target velocity
			Vector3 targetVelocity = moveDirection * targetSpeed;

			// Check for wall collision prevention
			if (input.magnitude > 0.01f)
			{
				targetVelocity = PreventWallCollision(targetVelocity, moveDirection);
			}

			// Smoothly interpolate towards target velocity (use same force for both; ramp is in target speed)
			float acceleration = Mathf.Lerp(MoveForce, SprintForce, _sprintBuildup);
			if (!Grounded) acceleration *= AirControl;

			Vector3 newVelocity;
			if (unlimitedMaxVelocity)
			{
				Vector3 desiredDelta = (targetVelocity - horizontalVelocity);
				newVelocity = horizontalVelocity + desiredDelta * Mathf.Clamp01(acceleration * Time.fixedDeltaTime);
			}
			else
			{
				newVelocity = Vector3.Lerp(horizontalVelocity, targetVelocity, acceleration * Time.fixedDeltaTime);
			}

			// Landing: apply extra friction so we don't slide (bleed horizontal speed toward intended movement)
			if (Grounded && _landingGraceTimer > 0f && LandingFriction > 0f)
			{
				Vector3 horizontalNew = new Vector3(newVelocity.x, 0f, newVelocity.z);
				horizontalNew = Vector3.Lerp(horizontalNew, targetVelocity, Mathf.Clamp01(LandingFriction * Time.fixedDeltaTime));
				newVelocity = new Vector3(horizontalNew.x, newVelocity.y, horizontalNew.z);
			}

			// When no input: instant stop on ground, air drag in air
			if (input.magnitude < 0.01f)
			{
				if (Grounded)
				{
					newVelocity = new Vector3(0f, newVelocity.y, 0f);
				}
				else
				{
					newVelocity = Vector3.Lerp(horizontalVelocity, Vector3.zero, AirDrag * Time.fixedDeltaTime);
				}
			}

			// Validate final velocity
			if (float.IsNaN(newVelocity.x) || float.IsInfinity(newVelocity.x)) newVelocity.x = 0f;
			if (float.IsNaN(newVelocity.z) || float.IsInfinity(newVelocity.z)) newVelocity.z = 0f;

			// Set the new velocity (preserve Y for gravity)
			_rigidbody.linearVelocity = new Vector3(newVelocity.x, currentVelocity.y, newVelocity.z);
		}

		private Vector3 PreventWallCollision(Vector3 targetVelocity, Vector3 moveDirection)
		{
			// Cast a ray in the movement direction to detect walls
			Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
			RaycastHit hit;

			if (Physics.Raycast(rayOrigin, moveDirection, out hit, WallDetectionDistance * 1.5f, GroundLayers, QueryTriggerInteraction.Ignore))
			{
				// Check if the wall is vertical enough
				float wallAngle = Vector3.Angle(hit.normal, Vector3.up);
				if (wallAngle > WallAngleThreshold)
				{
					// Project the target velocity onto the wall surface to slide along it
					Vector3 wallNormal = hit.normal;
					Vector3 projectedVelocity = Vector3.ProjectOnPlane(targetVelocity, wallNormal);

					// If the projected velocity is too small, try to slide along the wall
					if (projectedVelocity.magnitude < targetVelocity.magnitude * 0.3f)
					{
						Vector3 wallSlideDirection = Vector3.Cross(wallNormal, Vector3.up).normalized;
						float dot = Vector3.Dot(moveDirection, wallSlideDirection);
						if (dot < 0) wallSlideDirection = -wallSlideDirection;

						projectedVelocity = wallSlideDirection * targetVelocity.magnitude;
					}

					return projectedVelocity;
				}
			}

			return targetVelocity;
		}

		private static float ClampAngle(float angle, float min, float max)
		{
			if (angle < -360f) angle += 360f;
			if (angle > 360f) angle -= 360f;
			return Mathf.Clamp(angle, min, max);
		}

		// ------------------------ PUBLIC STATE HANDLER ------------------------
		public void ApplyFrozenState(bool freeze)
		{
			_isFrozen = freeze;
			if (_rigidbody == null) return;
			if (freeze)
			{
				_rigidbody.linearVelocity = Vector3.zero;
				_rigidbody.angularVelocity = Vector3.zero;
				_rigidbody.constraints |= RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionZ;
			}
			else
			{
				_rigidbody.constraints &= ~(RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionZ);
			}
		}

		public void SetRestricted(bool value)
		{
			restricted = value;
			if (restricted)
			{
				// also clear transient inputs
				_input.jump = false;
				_input.sprint = false;
				_input.slide = false;
				_input.dash = false;
			}
		}

		public void SetUnlimitedMaxVelocity(bool value)
		{
			unlimitedMaxVelocity = value;
		}

		// ------------------------ ANIMATOR PARAMETERS ------------------------
		private void UpdateAnimatorParameters()
		{
			if (animator == null || _input == null) return;

			if (animator.runtimeAnimatorController == null)
			{
				return; // Can't set parameters without a controller
			}

			// Update Moving bool - true when player has movement input or is moving
			Vector2 input = restricted ? Vector2.zero : _input.move;
			Vector3 horizontalVelocity = new Vector3(_rigidbody.linearVelocity.x, 0f, _rigidbody.linearVelocity.z);
			bool isMoving = input.magnitude > 0.01f || horizontalVelocity.magnitude > 0.1f;

			// Check if parameter exists before setting
			if (HasParameter("Moving"))
			{
				animator.SetBool("Moving", isMoving);
			}

			// Update isSliding bool
			if (HasParameter("isSliding"))
			{
				animator.SetBool(IsSlidingBool, _isSliding);
			}
		}

		private bool HasParameter(string paramName)
		{
			if (animator == null) return false;
			foreach (AnimatorControllerParameter param in animator.parameters)
			{
				if (param.name == paramName) return true;
			}
			return false;
		}

		// ------------------------ DEBUG: Camera forward raycast ------------------------
		/// <summary>
		/// Casts a ray forward from the main camera, logs the hit collider/object, and in Editor selects it for quick access.
		/// Trigger with CameraRaycastDebugKey (default F8). Last hit is stored in LastCameraRaycastHitObject and LastCameraRaycastHit.
		/// </summary>
		public void DebugCameraRaycast()
		{
			Camera cam = Camera.main;
			if (cam == null)
			{
				Debug.LogWarning("[DebugCameraRaycast] No main camera found.");
				return;
			}

			Vector3 origin = cam.transform.position;
			Vector3 direction = cam.transform.forward;
			float maxDist = CameraRaycastDebugDistance;

			LastCameraRaycastHitObject = null;

			if (Physics.Raycast(origin, direction, out RaycastHit hit, maxDist))
			{
				LastCameraRaycastHit = hit;
				LastCameraRaycastHitObject = hit.collider.gameObject;

				string path = GetGameObjectPath(LastCameraRaycastHitObject);
				Debug.Log($"[DebugCameraRaycast] HIT: <b>{LastCameraRaycastHitObject.name}</b> | " +
						  $"Layer: {LayerMask.LayerToName(LastCameraRaycastHitObject.layer)} ({LastCameraRaycastHitObject.layer}) | " +
						  $"Tag: {LastCameraRaycastHitObject.tag} | " +
						  $"Distance: {hit.distance:F2} | " +
						  $"Collider: {hit.collider.GetType().Name} | " +
						  $"Path: {path}");

#if UNITY_EDITOR
				Selection.activeGameObject = LastCameraRaycastHitObject;
				EditorGUIUtility.PingObject(LastCameraRaycastHitObject);
#endif
			}
			else
			{
				Debug.Log($"[DebugCameraRaycast] No hit within {maxDist}m.");
			}
		}

		private static string GetGameObjectPath(GameObject go)
		{
			if (go == null) return "";
			string path = go.name;
			Transform t = go.transform.parent;
			while (t != null)
			{
				path = t.name + "/" + path;
				t = t.parent;
			}
			return path;
		}
	}
}
