using System;


namespace hoZer.Dialogue
{
	[Serializable]
	public class St_Dg_WaitForInput : State<DialogueManager>
	{
		public override void OnEnter(State lastState)
		{
			base.OnEnter(lastState);
		}

		public override void OnUpdate()
		{
			base.OnUpdate();

			// Advance on a left click, the keyboard's space or 1, 2 and 3, or a controller's face
			// buttons. DialogueInput owns that list so this state and the streaming one cannot
			// disagree about what "carry on" is.
			if (DialogueInput.ContinuedAnyhow())
				Proceed();
		}

		public override void OnExit(State nextState)
		{
			base.OnExit(nextState);
		}
	};
};
