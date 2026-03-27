using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Inputs
{
	public class CustomInputs : MonoBehaviour
	{
#if ENABLE_INPUT_SYSTEM
		private PlayerInput _playerInput;
#endif
		[Header("Character Input Values")]
		public Vector2 move;
		public Vector2 look;
		public bool jump;
		public bool sprint;

		public bool doubleJump;
		public bool slide;

		public bool dash;

		[Header("Movement Settings")]
		public bool analogMovement;

		[Header("Mouse Cursor Settings")]
		public bool cursorLocked = true;
		public bool cursorInputForLook = true;

#if ENABLE_INPUT_SYSTEM
		public void OnMove(InputValue value)
		{
			MoveInput(value.Get<Vector2>());
		}

		public void OnLook(InputValue value)
		{
			if (cursorInputForLook)
			{
				LookInput(value.Get<Vector2>());
			}
		}

		public void OnJump(InputValue value)
		{
			JumpInput(value.isPressed);
		}

		public void OnDoubleJump(InputValue value)
		{
			DoubleJumpInput(value.isPressed);
		}

		public void OnSprint(InputValue value)
		{
			SprintInput(value.isPressed);
		}

		public void OnSlide(InputValue value)
		{
			SlideInput(value.isPressed);
		}

		public void OnDash(InputValue value)
		{
			DashInput(value.isPressed);
		}
#endif


		public void MoveInput(Vector2 newMoveDirection)
		{
			move = newMoveDirection;
		}

		public void LookInput(Vector2 newLookDirection)
		{
			look = newLookDirection;
		}

		public void JumpInput(bool newJumpState)
		{
			jump = newJumpState;
		}

		public void DoubleJumpInput(bool newDoubleJumpState)
		{
			doubleJump = newDoubleJumpState;
		}



		public void SprintInput(bool newSprintState)
		{
			sprint = newSprintState;
		}

		public void SlideInput(bool newSlideState)
		{
			slide = newSlideState;
		}

		public void DashInput(bool newDashState)
		{
			dash = newDashState;
		}

		private void OnApplicationFocus(bool hasFocus)
		{
			SetCursorState(cursorLocked);
		}

		private void SetCursorState(bool newState)
		{
			Cursor.lockState = newState ? CursorLockMode.Locked : CursorLockMode.None;
		}


		public void ConsumeDash()
		{
			dash = false;
		}

#if ENABLE_INPUT_SYSTEM
		private void Update()
		{
			// Send Messages often only fires on press, not release. Poll the Jump action so we detect release and keep jump in sync.
			if (_playerInput == null) _playerInput = GetComponent<PlayerInput>();
			if (_playerInput == null) return;

			InputActionMap currentMap = _playerInput.currentActionMap;
			if (currentMap == null) return;
			InputAction jumpAction = currentMap.FindAction("Jump", false);
			if (jumpAction == null) return;

			bool currentlyPressed = jumpAction.IsPressed();
			if (jump && !currentlyPressed)
			{
				jump = false;
			}
		}
#endif
	}
}