using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
	public class StarterAssetsInputs : MonoBehaviour
	{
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

		[Header("Debug (input press/release logging)")]
		[Tooltip("Log Sprint press/release so each event is visible (no collapse).")]
		public bool logSprintInput;
		[Tooltip("Log Jump press/release so each event is visible (no collapse).")]
		public bool logJumpInput;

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
			if (logJumpInput)
			{
				bool pressed = value.isPressed;
				Debug.Log(pressed
					? "[Jump] PRESSED  (frame {Time.frameCount})"
					: "[Jump] RELEASED (frame {Time.frameCount})"
				);
			}
			JumpInput(value.isPressed);
		}

		public void OnDoubleJump(InputValue value)
		{
			DoubleJumpInput(value.isPressed);
		}

		public void OnSprint(InputValue value)
		{
			if (logSprintInput)
			{
				bool pressed = value.isPressed;
				// Different message + frame count so the console doesn't collapse repeated logs
				Debug.Log(pressed
					? $"[Sprint] PRESSED  (frame {Time.frameCount})"
					: $"[Sprint] RELEASED (frame {Time.frameCount})");
			}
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
	}

}