using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace hoZer
{
	public class State<_Focus> : State
		where _Focus : class, IStateMachine
	{
		protected new _Focus Focus => stateMachine as _Focus;
	};

	[Serializable]
	public class State
	{
		[HideInInspector] public GameObject gameObject;
		
		public IStateMachine stateMachine;

		protected StateMachineBase Focus => stateMachine as StateMachineBase;

		#region Overrideables

		// Real class virtuals, not default interface methods: a subclass override is what dispatch hits.

		public virtual void OnEnter(State lastState) { }

		public virtual void OnUpdate() { }

		public virtual void OnPhysics() { }

		public virtual void OnLateUpdate() { }

		public virtual void OnGizmos() { }

		public virtual void OnExit(State nextState) { }

		#endregion

		#region StateMachine Bindings

		protected virtual _State SetState<_State>()
			where _State : State, new()
				=> stateMachine.SetState<_State>();

		protected virtual _State SetState<_State>(_State state)
			where _State : State
				=> stateMachine.SetState(state);

		protected virtual State[] SetParallel(params State[] states)
			=> stateMachine.SetParallel(states);

		protected virtual _State Push<_State>()
			where _State : State, new()
				=> stateMachine.Push<_State>();

		protected virtual _State Push<_State>(_State state)
			where _State : State
				=> stateMachine.Push(state);

		protected virtual _State PushFirst<_State>()
			where _State : State, new()
				=> stateMachine.PushFirst<_State>();

		protected virtual _State PushFirst<_State>(_State state)
			where _State : State =>
				stateMachine.PushFirst(state);

		protected virtual State[] PushParallel(params State[] states)
			=> stateMachine.PushParallel(states);

		protected virtual State[] PushParallel(IEnumerable<State> states)
			=> stateMachine.PushParallel(states);

		protected virtual (_State1, _State2) PushParallel<_State1, _State2>()
			where _State1 : State, new()
			where _State2 : State, new()
				=> stateMachine.PushParallel<_State1, _State2>();

		protected virtual (_State1, _State2, _State3) PushParallel<_State1, _State2, _State3>()
			where _State1 : State, new()
			where _State2 : State, new()
			where _State3 : State, new()
				=> stateMachine.PushParallel<_State1, _State2, _State3>();

		protected virtual (_State1, _State2, _State3, _State4) PushParallel<_State1, _State2, _State3, _State4>()
			where _State1 : State, new()
			where _State2 : State, new()
			where _State3 : State, new()
			where _State4 : State, new()
				=> stateMachine.PushParallel<_State1, _State2, _State3, _State4>();

		protected virtual (_State1, State) PushParallel<_State1>(State passed1)
			where _State1 : State, new()
				=> stateMachine.PushParallel<_State1>(passed1);

		protected virtual (_State1, State, State) PushParallel<_State1>(
			State passed1,
			State passed2)
			where _State1 : State, new()
				=> stateMachine.PushParallel<_State1>(passed1, passed2);

		protected virtual (_State1, State, State, State) PushParallel<_State1>(
			State passed1,
			State passed2,
			State passed3)
			where _State1 : State, new()
				=> stateMachine.PushParallel<_State1>(passed1, passed2, passed3);

		protected virtual (_State1, _State2, State) PushParallel<_State1, _State2>(State passed1)
			where _State1 : State, new()
			where _State2 : State, new()
				=> stateMachine.PushParallel<_State1, _State2>(passed1);

		protected virtual (_State1, _State2, State, State) PushParallel<_State1, _State2>(
			State passed1,
			State passed2)
			where _State1 : State, new()
			where _State2 : State, new()
				=> stateMachine.PushParallel<_State1, _State2>(passed1, passed2);

		protected virtual (_State1, _State2, _State3, State) PushParallel<_State1, _State2, _State3>(State passed1)
			where _State1 : State, new()
			where _State2 : State, new()
			where _State3 : State, new()
				=> stateMachine.PushParallel<_State1, _State2, _State3>(passed1);

		protected virtual State[] PushParallelFirst(params State[] states)
			=> stateMachine.PushParallelFirst(states);

		protected virtual State[] PushParallelFirst(IEnumerable<State> states)
			=> stateMachine.PushParallelFirst(states);

		protected virtual _State AddParallel<_State>()
			where _State : State, new()
				=> stateMachine.AddParallel<_State>();

		protected virtual _State AddParallel<_State>(_State state)
			where _State : State
				=> stateMachine.AddParallel(state);

		protected virtual void Proceed() => stateMachine.Proceed();

		protected virtual void Clear() => stateMachine.Clear();

		#endregion
	};
};
