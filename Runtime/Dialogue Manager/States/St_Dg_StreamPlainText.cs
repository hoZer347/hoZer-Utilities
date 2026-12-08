using System;
using UnityEngine;


namespace hoZer.Dialogue
{
	[Serializable]
	public class St_Dg_StreamPlainText : State<DialogueManager>
	{
		[SerializeField] public string text;
		Duration duration;
		int end;

		public override void OnEnter(State lastState)
		{
			base.OnEnter(lastState);

			duration.Reset(Focus.textSpeed);

			// Laid out whole before the first letter shows, so no word re-wraps as it grows.
			end = Focus.Lay(text);
		}

		public override void OnUpdate()
		{
			base.OnUpdate();

			if (duration.Tick())
			{
				duration.Reset(Focus.textSpeed);

				Focus.Speak(Focus.Show(Focus.Shown + 1)); // Banjo-Kazooie-style pitched blip per character
			};

			// Off by default: a line types itself out, so nobody skips one they meant to read.
			if (DialogueInput.SkippedTheTyping())
			{
				Focus.Show(end);

				Proceed();

				return;
			};

			if (Focus.Shown >= end)
				Proceed();
		}
	};
};
