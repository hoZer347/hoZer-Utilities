using System;


namespace hoZer
{
	[Serializable]
	abstract public class StatusEffect : State<St_StatusEffects>
	{
		public abstract void Renew(StatusEffect fresh);

		public sealed override void OnEnter(State lastState)
		{
			Focus.Track(this);
			Begin();
		}

		public sealed override void OnExit(State nextState)
		{
			Focus.Forget(this);
			End();
		}

		protected virtual void Begin() { }

		protected virtual void End() { }
	};
};
