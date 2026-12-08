using System;
using UnityEngine.InputSystem;


namespace hoZer.Dialogue
{
	/// <summary>"Carry on", asked from both <see cref="St_Dg_WaitForInput"/> and <see cref="St_Dg_StreamPlainText"/>, so a new device is wired once.</summary>
	public static class DialogueInput
	{
		/// <summary>Any lettered face button, this frame. The Input System names them by position, so the four are the same on every pad.</summary>
		public static bool Continued()
		{
			// Null on a build with no pad attached, which is most of them.
			Gamepad pad = Gamepad.current;

			return pad != null
				&& (pad.buttonSouth.wasPressedThisFrame
					|| pad.buttonEast.wasPressedThisFrame
					|| pad.buttonWest.wasPressedThisFrame
					|| pad.buttonNorth.wasPressedThisFrame);
		}

		/// <summary>The spacebar, or any of 1, 2 and 3, numpad included: a key badge says "1" without saying which.</summary>
		public static bool ContinuedOnKeyboard()
		{
			Keyboard keys = Keyboard.current;

			return keys != null
				&& (keys.spaceKey.wasPressedThisFrame
					|| keys.digit1Key.wasPressedThisFrame
					|| keys.digit2Key.wasPressedThisFrame
					|| keys.digit3Key.wasPressedThisFrame
					|| keys.numpad1Key.wasPressedThisFrame
					|| keys.numpad2Key.wasPressedThisFrame
					|| keys.numpad3Key.wasPressedThisFrame);
		}

		/// <summary>A left click, this frame.</summary>
		public static bool ContinuedOnMouse()
		{
			Mouse mouse = Mouse.current;

			return mouse != null
			       && mouse.leftButton.wasPressedThisFrame;
		}

		/// <summary>Any hand: <see cref="ContinuedOnKeyboard"/>, <see cref="ContinuedOnMouse"/> or <see cref="Continued"/>. What both states ask.</summary>
		public static bool ContinuedAnyhow() => ContinuedOnKeyboard()
		                                        || ContinuedOnMouse()
		                                        || Continued();

		/// <summary>Whether a press is allowed to cut a line short; the game's own setting answers. Unset means it is not, which is the default.</summary>
		public static Func<bool> SkipsTheTyping;

		/// <summary>Carrying on while a line is still typing; asked by <see cref="St_Dg_StreamPlainText"/>. The press is asked first, as the setting may be costly to read.</summary>
		public static bool SkippedTheTyping() => ContinuedAnyhow()
		                                         && SkipsTheTyping != null
		                                         && SkipsTheTyping();
	};
};
