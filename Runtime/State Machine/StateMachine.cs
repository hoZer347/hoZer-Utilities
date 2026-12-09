using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
#if UNITY_EDITOR
using System;
using System.Reflection;
#endif


namespace hoZer
{
	/// <summary>MonoBehaviour state machine, a thin shell over <see cref="StateMachineCore"/> driven by its own Unity messages, so <see cref="NetStateMachine"/> can share the core.</summary>
	abstract public partial class StateMachine : MonoBehaviour, IStateMachine
	{
		[SerializeField, FormerlySerializedAs("m_startState")] StateReference _startState;

#if UNITY_EDITOR
		/// <summary>Keep low or zero unless debugging.</summary>
		[SerializeField, FormerlySerializedAs("m_maxSavedStates")] int maxSavedStates = 0;
#endif

		StateMachineCore _core;

		protected StateMachineCore Core => _core ??= new StateMachineCore(this);

		public State Current => Core.Current;

		#region IStateMachine forwarding

		public _State SetState<_State>() where _State : State, new() => Core.SetState<_State>();
		public _State SetState<_State>(_State state) where _State : State => Core.SetState(state);
		public State[] SetParallel(params State[] states) => Core.SetParallel(states);
		public State[] SetParallel(IEnumerable<State> states) => Core.SetParallel(states);
		public _State Push<_State>() where _State : State, new() => Core.Push<_State>();
		public _State Push<_State>(_State state) where _State : State => Core.Push(state);
		public _State PushFirst<_State>() where _State : State, new() => Core.PushFirst<_State>();
		public _State PushFirst<_State>(_State state) where _State : State => Core.PushFirst(state);
		public State[] PushParallel(params State[] states) => Core.PushParallel(states);
		public State[] PushParallel(IEnumerable<State> states) => Core.PushParallel(states);
		public State[] PushParallelFirst(params State[] states) => Core.PushParallelFirst(states);
		public State[] PushParallelFirst(IEnumerable<State> states) => Core.PushParallelFirst(states);
		public _State AddParallel<_State>() where _State : State, new() => Core.AddParallel<_State>();
		public _State AddParallel<_State>(_State state) where _State : State => Core.AddParallel(state);
		public State Proceed() => Core.Proceed();
		public void Clear() => Core.Clear();
		public void Disable() => Core.Disable();
		public void Enable() => Core.Enable();

		#endregion

		protected virtual void OnStart() { }

		protected virtual void OnUpdate() { }

		protected virtual void OnPhysics() { }

		protected virtual void OnLateUpdate() { }

		protected virtual void OnGizmos() { }

		protected void Start()
		{
#if UNITY_EDITOR
			Core.MaxSavedStates = maxSavedStates;
#endif
			OnStart();
			Core.Begin(_startState?.Create());
		}

		protected void Update()
		{
			OnUpdate();
			Core.Tick(Time.deltaTime);
		}

		protected void FixedUpdate()
		{
			OnPhysics();
			Core.Physics();
		}

		protected void LateUpdate()
		{
			OnLateUpdate();
			Core.Late();
		}

		protected void OnDrawGizmos()
		{
			OnGizmos();
			Core.Gizmos();
		}

#if UNITY_EDITOR
		/// <summary>Editor hook used by the inspector's "Flush State History" button.</summary>
		public string FlushStateHistory() => Core.FlushStateHistory();

		/// <summary>Editor hook used by the State Machine Monitor to read the queue and history.</summary>
		public StateMachineCore Inspect => Core;
#endif
	};
};
