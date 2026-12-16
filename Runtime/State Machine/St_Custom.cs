using System;
using UnityEngine.Scripting.APIUpdating;


namespace hoZer
{
	[Serializable, MovedFrom(false, sourceClassName: "CustomState")]
	sealed public class St_Custom : State
	{
		TransitionHook _onEnter;
		StateHook _onUpdate;
		StateHook _onPhysics;
		StateHook _onLateUpdate;
		StateHook _onGizmos;
		TransitionHook _onExit;

		public TransitionHook onEnter
		{
			get => _onEnter ??= new();
			set => onEnter.Set(value);
		}

		public StateHook onUpdate
		{
			get => _onUpdate ??= new();
			set => onUpdate.Set(value);
		}

		public StateHook onPhysics
		{
			get => _onPhysics ??= new();
			set => onPhysics.Set(value);
		}

		public StateHook onLateUpdate
		{
			get => _onLateUpdate ??= new();
			set => onLateUpdate.Set(value);
		}

		public StateHook onGizmos
		{
			get => _onGizmos ??= new();
			set => onGizmos.Set(value);
		}

		public TransitionHook onExit
		{
			get => _onExit ??= new();
			set => onExit.Set(value);
		}

		public override void OnEnter(State lastState) => _onEnter?.Invoke(lastState, this);

		public override void OnUpdate() => _onUpdate?.Invoke(this);

		public override void OnPhysics() => _onPhysics?.Invoke(this);

		public override void OnLateUpdate() => _onLateUpdate?.Invoke(this);

		public override void OnGizmos() => _onGizmos?.Invoke(this);

		public override void OnExit(State nextState) => _onExit?.Invoke(nextState, this);
	};
};
