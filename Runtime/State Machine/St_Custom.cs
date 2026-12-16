using System;
using UnityEngine.Scripting.APIUpdating;


namespace hoZer
{
	[Serializable, MovedFrom(false, sourceClassName: "CustomState")]
	sealed public class St_Custom : State
	{
		public Action onEnter = () => { };
		public Action<State, State> onEnterWith = (lastState, state) => { };
		public Action onUpdate = () => { };
		public Action<State> onUpdateWith = state => { };
		public Action onPhysics = () => { };
		public Action<State> onPhysicsWith = state => { };
		public Action onLateUpdate = () => { };
		public Action<State> onLateUpdateWith = state => { };
		public Action onGizmos = () => { };
		public Action<State> onGizmosWith = state => { };
		public Action onExit = () => { };
		public Action<State, State> onExitWith = (nextState, state) => { };

		public override void OnEnter(State lastState)
		{
			onEnter?.Invoke();
			onEnterWith?.Invoke(lastState, this);
		}

		public override void OnUpdate()
		{
			onUpdate?.Invoke();
			onUpdateWith?.Invoke(this);
		}

		public override void OnPhysics()
		{
			onPhysics?.Invoke();
			onPhysicsWith?.Invoke(this);
		}

		public override void OnLateUpdate()
		{
			onLateUpdate?.Invoke();
			onLateUpdateWith?.Invoke(this);
		}

		public override void OnGizmos()
		{
			onGizmos?.Invoke();
			onGizmosWith?.Invoke(this);
		}

		public override void OnExit(State nextState)
		{
			onExit?.Invoke();
			onExitWith?.Invoke(nextState, this);
		}
	};
};
