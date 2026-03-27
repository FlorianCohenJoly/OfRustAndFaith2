using System;
using MoreMountains.Feedbacks;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
	[RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
	[RequireComponent(typeof(PlayerInput))]
#endif
	public class FirstPersonController : MonoBehaviour
	{
		[Header("Player")]
		public float MoveSpeed = 4.0f;
		public float SprintSpeed = 6.0f;
		public float RotationSpeed = 1.0f;
		public float SpeedChangeRate = 10.0f;
		public float JumpHeight = 1.2f;
		public float DoubleJumpHeight = 1.0f;
		public float Gravity = -15.0f;
		public float JumpTimeout = 0.1f;
		public float FallTimeout = 0.15f;
		public bool EnableDoubleJump = true;

		[Header("Slide")]
		public float SlideSpeed = 8.0f;
		public float SlideDuration = 1.0f;
		public float SlideCameraHeight = -0.5f;
		public float SlideCameraTransitionSpeed = 5.0f;
		public float MinSlideSpeed = 3.0f;

		[Header("Dash")]
		public float DashDistance = 5.0f;
		public float DashDuration = 0.2f;
		public float DashCooldown = 1.0f;

		private bool _isDashing = false;
		private bool _dashRequested = false;
		private bool _canDash = true;
		private Vector3 _dashDirection;
		private float _dashTimer = 0f;
		private float _dashCooldownTimer = 0f;


		[Header("Player Grounded")]
		public bool Grounded = true;
		public float GroundedOffset = -0.14f;
		public float GroundedRadius = 0.5f;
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

		// Animator parameter names
		private static readonly int JumpTrigger = Animator.StringToHash("Jump");
		private static readonly int IsSlidingBool = Animator.StringToHash("isSliding");

		// Internal variables
		private float _cinemachineTargetPitch;
		private float _speed;
		private float _rotationVelocity;
		private float _verticalVelocity;
		private float _terminalVelocity = 53.0f;

		private float _jumpTimeoutDelta;
		private float _fallTimeoutDelta;

		private bool _hasDoubleJumped = false;
		private bool _jumpInputPressed = false;
		private bool _previousJumpInput = false;
		private bool _hasJumped = false;


		private bool _isSliding = false;
		private float _slideTimer = 0.0f;
		private Vector3 _slideDirection;
		private float _originalCameraHeight;
		private bool _slideRequested = false;

#if ENABLE_INPUT_SYSTEM
		private PlayerInput _playerInput;
#endif
		private CharacterController _controller;
		private StarterAssetsInputs _input;
		private GameObject _mainCamera;

		private const float _threshold = 0.01f;

		private bool IsCurrentDeviceMouse
		{
			get
			{
#if ENABLE_INPUT_SYSTEM
				return _playerInput.currentControlScheme == "KeyboardMouse";
#else
				return false;
#endif
			}
		}

		private void Awake()
		{
			if (_mainCamera == null)
				_mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
		}

	private void Start()
	{
		_controller = GetComponent<CharacterController>();
		_input = GetComponent<StarterAssetsInputs>();
#if ENABLE_INPUT_SYSTEM
		_playerInput = GetComponent<PlayerInput>();
#endif
		_jumpTimeoutDelta = JumpTimeout;
		_fallTimeoutDelta = FallTimeout;

		if (CinemachineCameraTarget != null)
			_originalCameraHeight = CinemachineCameraTarget.transform.localPosition.y;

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
			HandleSlideInput();
			JumpAndGravity();
			DoubleJump();
			GroundedCheck();
			Move();
			UpdateSlide();
			HandleDashInput();
			UpdateDash();
			UpdateAnimatorParameters();

		}

		private void LateUpdate()
		{
			CameraRotation();
		}

		// ------------------------ SLIDE LOGIC ------------------------
		private void HandleSlideInput()
		{
			// Trigger slide only on a press event
			if (_input.slide && _input.sprint && !_slideRequested)
			{
				_slideRequested = true;
				Debug.Log("Slide requested!");
			}
		}

		private void UpdateSlide()
		{
			float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0f, _controller.velocity.z).magnitude;

			// Check if we should start sliding
			if (_slideRequested && CanStartSlide())
			{
				StartSlide();
				_slideRequested = false; // consume the request
			}

			if (_isSliding)
			{
				_slideTimer -= Time.deltaTime;

				// End slide if timer runs out, player releases input, or not grounded
				if (_slideTimer <= 0.0f || !Grounded || !_input.sprint || !_input.slide)
				{
					EndSlide();
				}

				SlideMovement();
			}

			UpdateSlideCameraPosition();
		}

		private bool CanStartSlide()
		{
			if (!Grounded || _isSliding) return false;

			float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0f, _controller.velocity.z).magnitude;
			return currentHorizontalSpeed >= MinSlideSpeed;
		}

		private void StartSlide()
		{
			_isSliding = true;
			_slideTimer = SlideDuration;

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
		}

		private void EndSlide()
		{
			_isSliding = false;
			_slideTimer = 0.0f;
		}

		private void SlideMovement()
		{
			float slideProgress = 1.0f - (_slideTimer / SlideDuration);
			float currentSlideSpeed = Mathf.Lerp(SlideSpeed, MoveSpeed * 0.5f, slideProgress);

			Vector3 slideMovement = _slideDirection * currentSlideSpeed * Time.deltaTime;
			_controller.Move(slideMovement + new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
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
			if (_input.dash && _canDash)
			{
				_dashRequested = true;
			}
		}

		private void UpdateDash()
		{
			if (_dashRequested && !_isDashing)
			{
				StartDash();
				_dashRequested = false;
			}

			if (_isDashing)
			{
				_dashTimer -= Time.deltaTime;
				float dashStep = DashDistance / DashDuration * Time.deltaTime;
				_controller.Move(_dashDirection * dashStep);
				_controller.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);

				if (_dashTimer <= 0f)
				{
					EndDash();
				}
			}

			if (!_canDash)
			{
				_dashCooldownTimer -= Time.deltaTime;
				if (_dashCooldownTimer <= 0f)
				{
					_canDash = true;
				}
			}
		}

		private void StartDash()
		{
			_isDashing = true;
			_dashTimer = DashDuration;
			_canDash = false;
			_dashCooldownTimer = DashCooldown;

			Vector3 moveInput = new Vector3(_input.move.x, 0f, _input.move.y);
			_dashDirection = moveInput.sqrMagnitude > 0.01f ? transform.TransformDirection(moveInput.normalized) : transform.forward;

			if (dashFeedback != null)
			{
				dashFeedback.PlayFeedbacks();
			}
		}

		private void EndDash()
		{
			_isDashing = false;
		}


		// ------------------------ OTHER MOVEMENT ------------------------
		private void GroundedCheck()
		{
			Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
			bool wasGrounded = Grounded;
			Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);

			if (Grounded && !wasGrounded)
			{

				if (_hasJumped && !_hasDoubleJumped && jumpFeedback != null)
				{
					jumpFeedback.PlayFeedbacks();
				}
				// Si on atterrit après un double saut → jouer le feedback
				if (_hasDoubleJumped && jumpFeedback != null)
				{
					
					doubleJumpFeedback.PlayFeedbacks();
				}

				// Reset pour pouvoir refaire un double saut plus tard
				_hasDoubleJumped = false;
			}
		}

		private void CameraRotation()
		{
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
			if (_isSliding)
			{
				SlideMovement();
				return;
			}

			bool isSprintingOnly = _input.sprint && !_input.slide;
			float targetSpeed = isSprintingOnly ? SprintSpeed : MoveSpeed;
			if (_input.move == Vector2.zero) targetSpeed = 0f;

			float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0f, _controller.velocity.z).magnitude;
			float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;
			if (currentHorizontalSpeed < targetSpeed - 0.1f || currentHorizontalSpeed > targetSpeed + 0.1f)
				_speed = Mathf.Round(Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * SpeedChangeRate) * 1000f) / 1000f;
			else
				_speed = targetSpeed;

			Vector3 inputDirection = transform.right * _input.move.x + transform.forward * _input.move.y;
			_controller.Move(inputDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
		}

		private void JumpAndGravity()
		{
			if (Grounded)
			{
				_fallTimeoutDelta = FallTimeout;

				if (_verticalVelocity < 0f) _verticalVelocity = -2f;

				if (_input.jump && _jumpTimeoutDelta <= 0f)
				{
					_verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
					_hasJumped = true;
					
					// Trigger Jump animation
					if (animator != null && HasParameter("Jump"))
					{
						animator.SetTrigger(JumpTrigger);
					}
				}

				if (_jumpTimeoutDelta >= 0f) _jumpTimeoutDelta -= Time.deltaTime;
			}
			else
			{
				_jumpTimeoutDelta = JumpTimeout;
				if (_fallTimeoutDelta >= 0f) _fallTimeoutDelta -= Time.deltaTime;
			}
			if (_verticalVelocity < _terminalVelocity) _verticalVelocity += Gravity * Time.deltaTime;
		}

		private void DoubleJump()
		{
			_jumpInputPressed = _input.jump && !_previousJumpInput;
			_previousJumpInput = _input.jump;

			if (EnableDoubleJump && !Grounded && _jumpInputPressed && !_hasDoubleJumped)
			{
				_verticalVelocity = Mathf.Sqrt(DoubleJumpHeight * -2f * Gravity);
				_hasDoubleJumped = true;


			}

		if (!Grounded)
			_input.jump = false;
	}

	private void UpdateAnimatorParameters()
	{
		if (animator == null) return;

		// Update Moving bool - true when player has movement input or is moving
		bool isMoving = _input.move.magnitude > 0.01f || 
		               new Vector3(_controller.velocity.x, 0f, _controller.velocity.z).magnitude > 0.1f;
		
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

	private static float ClampAngle(float angle, float min, float max)
	{
		if (angle < -360f) angle += 360f;
		if (angle > 360f) angle -= 360f;
		return Mathf.Clamp(angle, min, max);
	}
}
}
